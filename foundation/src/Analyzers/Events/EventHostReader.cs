using System.Collections.Immutable;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Authorization;
using Rocket.Surgery.LaunchPad.Json;

namespace Rocket.Surgery.LaunchPad.Analyzers.Events;

/// <summary>
///     Reads an event host and every event it lists. The generators read the hosts they write with it, and
///     <see cref="EventHostAnalyzer" /> reports what is wrong with a host from the same reading.
/// </summary>
internal static class EventHostReader
{
    private const string DefaultRoutePrefix = "events";
    private const string EventsSuffix = "Events";

    // What a server-sent event's name can hold on one line and what a topic can be named after.
    private static readonly Regex ValidName = new("^[A-Za-z0-9._-]+\\z", RegexOptions.CultureInvariant);

    // The versions Asp.Versioning's parser reads, which an operation can have: a number (2, 2.1) or a date (2024-12-01, 2024-12-01.2), and a
    // status (2.1-beta.1). The version names a document, so a status has ASCII letters only and no empty part, and the v an operation's path
    // leaves out (v2) is left out here too.
    private static readonly Regex ValidVersion = new(
        "^[vV]?((?<date>[0-9]{4}-[0-9]{2}-[0-9]{2})([.][0-9]+([.][0-9]+)?)?|[0-9]+([.][0-9]+)?)(-[A-Za-z][A-Za-z0-9]*([.][A-Za-z0-9]+)*)?\\z",
        RegexOptions.CultureInvariant
    );

    // The events a browser's EventSource raises about the connection itself.
    private static readonly HashSet<string> ReservedNames = [with(StringComparer.OrdinalIgnoreCase), "open", "error"];

    // What a topic can be named: it starts and ends with a letter or a digit.
    private static readonly Regex ValidTopic = new("^[A-Za-z0-9]([A-Za-z0-9._-]{0,258}[A-Za-z0-9])?\\z", RegexOptions.CultureInvariant);

    // What a subscription can be named, as a topic but shorter.
    private static readonly Regex ValidSubscription = new("^[A-Za-z0-9]([A-Za-z0-9._-]{0,48}[A-Za-z0-9])?\\z", RegexOptions.CultureInvariant);

    // The settings of [EventHost] that are about the clients that connect to the application, which only some transports have.
    private static readonly string[] ClientSettings = ["Group", "RoutePrefix", "Policy", "Roles", "AuthenticationSchemes", "AllowAnonymous"];

    // What MakeHostPartialCodeFix reads: an event host is static too.
    private static readonly ImmutableDictionary<string, string?> CodeFixProperties = ImmutableDictionary<string, string?>.Empty.Add("static", "true");

    /// <summary>
    ///     Reads a host, or null when nothing can be generated for it: it is not a static partial class, its transport's package is not
    ///     referenced, or it would let in clients that what its author wrote keeps out. A listing that is wrong is left out, so the host has its methods and the listing's own error is the only one shown.
    /// </summary>
    /// <param name="host">The class with <c>[EventHost]</c>.</param>
    /// <param name="compilation">The compilation the host is in.</param>
    /// <param name="report">Takes what is wrong with the host.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <param name="documentation">The documentation of the types in referenced assemblies (<see cref="Documentation.Provider" />).</param>
    public static EventHostReading? Read(
        INamedTypeSymbol host,
        Compilation compilation,
        Action<Diagnostic>? report,
        CancellationToken cancellationToken,
        IReadOnlyDictionary<string, DocumentationEntry>? documentation = null
    )
    {
        documentation ??= ImmutableDictionary<string, DocumentationEntry>.Empty;
        if (EventNames.EventHost(host) is not { } attribute) return null;
        var hostLocation = host.Locations.FirstOrDefault();
        var attributeLocation = Location(attribute, cancellationToken) ?? hostLocation;
        void Report(DiagnosticDescriptor descriptor, Location? location, params object[] arguments) => report?.Invoke(Diagnostic.Create(descriptor, location, arguments));

        var canEmit = IsStaticPartial(host, cancellationToken);
        if (!canEmit) report?.Invoke(Diagnostic.Create(EventDiagnostics.HostMustBeStaticPartial, hostLocation, CodeFixProperties, host.Name));

        var transport = attribute.ConstructorArguments is [{ Value: int value }] ? Transport(value) : EventTransportKind.Unknown;
        if (transport is EventTransportKind.Unknown) canEmit = false;
        var listings = EventNames.Listings(host).ToArray();
        if (listings.Length == 0) Report(EventDiagnostics.HostSendsNothing, hostLocation, host.Name, "is an event host that lists no event");
        var sends = Sends(listings);
        var isBroker = transport is EventTransportKind.AzureServiceBus;
        var receives = isBroker && listings.Any(EventNames.IsReceived);
        foreach (var (does, name, package, type) in EventNames.Packages(transport, sends, receives))
        {
            if (compilation.GetTypeByMetadataName(type) is { }) continue;
            Report(EventDiagnostics.PackageNotReferenced, attributeLocation, host.Name, does, name, package);
            canEmit = false;
        }

        var hasOutbox = isBroker && sends;
        var hasInbox = receives && HasInbox(attribute);
        if (hasInbox && compilation.GetTypeByMetadataName(EventNames.InboxExtensions) is null)
        {
            Report(EventDiagnostics.InboxPackageNotReferenced, attributeLocation, host.Name, EventNames.InboxPackage);
            canEmit = false;
        }

        void ReportUnused(string reason, params string[] settings)
        {
            string[] unused = [.. attribute.NamedArguments.Select(a => a.Key).Where(settings.Contains)];
            if (unused.Length > 0) Report(EventDiagnostics.SettingNotUsed, attributeLocation, host.Name, string.Join(" and ", unused), reason);
        }

        if (isBroker)
        {
            ReportUnused("over a broker, which decides itself who may read from it", ClientSettings);
            if (!sends && !hasInbox) ReportUnused("on a host that sends no event and has no inbox", "DbContext");
            if (!receives) ReportUnused("on a host that receives no event", "Subscription", "Inbox");
        }
        else if (transport is not EventTransportKind.Unknown)
        {
            ReportUnused("over a transport that keeps no outbox", "DbContext");
            ReportUnused("over a transport that receives no events", "Subscription", "Inbox");
        }

        var subscription = receives ? Argument(attribute, "Subscription") as string : null;
        if (receives && ( subscription is null || !ValidSubscription.IsMatch(subscription) ))
        {
            Report(EventDiagnostics.SubscriptionNotValid, attributeLocation, host.Name, subscription is null ? "names no subscription" : $"names the subscription '{subscription}'");
            canEmit = false;
        }

        var needsContext = hasOutbox || hasInbox;
        var dbContext = needsContext ? DbContext(host, attribute, sends, compilation, Report, attributeLocation, cancellationToken) : null;
        if (needsContext && dbContext is null) canEmit = false;

        if (!CanAuthorize(host, transport, Report, cancellationToken)) canEmit = false;
        // LPAD4012, which the generators report (UnreadableSettings).
        var isReadable = !Unreadable(attribute).Any();
        if (!isBroker && !isReadable) canEmit = false;
        var policies = Strings(attribute, "Policy");
        var roles = Strings(attribute, "Roles");
        var schemes = Strings(attribute, "AuthenticationSchemes");
        var allowAnonymous = Argument(attribute, "AllowAnonymous") is true;
        var rules = AccessStatements.Rules(host);
        string[] authorization =
        [
            .. new[] { ("Policy", policies), ("Roles", roles), ("AuthenticationSchemes", schemes) }.Where(s => s.Item2.Length > 0).Select(s => s.Item1),
            .. rules.Select(rule => $"[{AccessStatements.ShortText(rule.Attribute)}]"),
        ];
        if (allowAnonymous && authorization.Length > 0 && isReadable && !isBroker)
        {
            Report(EventDiagnostics.AnonymousWithAuthorization, attributeLocation, host.Name, string.Join(" and ", authorization));
            // Whatever becomes of the error, the host stays closed.
            allowAnonymous = false;
        }

        var events = ReadEvents(host, transport, listings, compilation, Report, documentation, cancellationToken);
        if (!canEmit) return null;
        var model = new EventHostModel(
                host.ContainingNamespace is { IsGlobalNamespace: false } ns ? ns.ToDisplayString() : null,
                host.Name,
                host.FullyQualified(),
                host.DeclaredAccessibility == Accessibility.Public ? "public" : "internal",
                transport,
                "/" + RouteText.Join(Argument(attribute, "RoutePrefix") as string ?? DefaultRoutePrefix, Argument(attribute, "Group") as string ?? Group(host.Name)),
                policies.ToEquatableArray(),
                roles.ToEquatableArray(),
                schemes.ToEquatableArray(),
                allowAnonymous,
                events.Select(e => e.Listing).ToEquatableArray()
            )
        {
            DbContext = dbContext?.FullyQualified(),
            HasInbox = hasInbox,
            Subscription = subscription,
            Description = Documentation.Summary(host, documentation),
            AccessRules = rules.Select(rule => AccessStatements.Model(rule.Attribute)).ToEquatableArray(),
            HasEndpointAccess = compilation.GetTypeByMetadataName(AccessStatements.EventHostAccess) is { },
            HasAccessRules = compilation.GetTypeByMetadataName(AccessStatements.Rule) is { },
        };
        return new(model, LocationInfo.From(attributeLocation) ?? LocationInfo.None, events.Select(e => e.Location).ToEquatableArray());
    }

    /// <summary>
    ///     The settings of a host and the events it lists that can't be read, or ask for less than they say. Only a generator can tell: it doesn't
    ///     see a constant that another one writes, which an analyzer does.
    /// </summary>
    public static IEnumerable<UnreadableSetting> UnreadableSettings(INamedTypeSymbol host, CancellationToken cancellationToken)
    {
        if (EventNames.EventHost(host) is not { ConstructorArguments: [{ Value: int value }] } attribute) return [];
        var transport = Transport(value);
        if (transport is EventTransportKind.Unknown) return [];
        var isBroker = transport is EventTransportKind.AzureServiceBus;
        // What a host only receives over a broker is the compiler's or the analyzer's to report over another transport.
        var listings = EventNames.Listings(host).Where(listing => isBroker || !EventNames.IsReceived(listing)).ToArray();
        var receives = listings.Any(EventNames.IsReceived);
        // Who may connect and where to do nothing at all over a broker (LPAD4034).
        var settings = isBroker
            ? Unreadable(attribute, "Subscription").Where(_ => receives).Select(setting => (setting, HostReader.ValueNotReadable))
            : Unreadable(attribute);
        var location = LocationInfo.From(Location(attribute, cancellationToken));
        return settings.Select(s => new UnreadableSetting(host.Name, s.Item1, s.Item2, location))
                       .Concat(listings.SelectMany(listing => Unreadable(host, listing, cancellationToken)));
    }

    // Sent under another name, or described in another document, an event would reach nobody or the wrong readers.
    private static IEnumerable<UnreadableSetting> Unreadable(INamedTypeSymbol host, AttributeData listing, CancellationToken cancellationToken)
    {
        if (listing.AttributeClass!.TypeArguments[0] is not INamedTypeSymbol type) yield break;
        var attribute = $"[{( EventNames.IsReceived(listing) ? "Receives" : "Sends" )}<{type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)}>]";
        foreach (var setting in Unreadable(listing, "Version", "Audience"))
        {
            yield return new UnreadableSetting(host.Name, $"the {setting} of its {attribute}", HostReader.ValueNotReadable, LocationInfo.From(Location(listing, cancellationToken)));
        }

        if (EventAttribute(type) is { } named && Unreadable(named, "Name").Any())
        {
            yield return new UnreadableSetting(type.Name, "the Name of its [Event]", HostReader.ValueNotReadable, LocationInfo.From(Location(named, cancellationToken)));
        }
    }

    private static IEnumerable<string> Unreadable(AttributeData attribute, params string[] settings) =>
        attribute.NamedArguments.Where(a => a.Value.Kind == TypedConstantKind.Error && settings.Contains(a.Key)).Select(a => a.Key);

    private static AttributeData? EventAttribute(INamedTypeSymbol type) => type.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is(EventNames.EventAttribute));

    // Something in front of the application can decide by its path who reaches an endpoint, so a host isn't mapped to another one either.
    private static IEnumerable<(string Setting, string Problem)> Unreadable(AttributeData attribute) =>
    [
        .. HostReader.UnreadableAuthorization(attribute.NamedArguments),
        .. Unreadable(attribute, "Group", "RoutePrefix").Select(setting => (setting, HostReader.ValueNotReadable)),
    ];

    // The hooks of the generated class, which the application implements.
    private static readonly string[] Hooks = ["ConfigureEndpoint", "ConfigureConnections"];

    // What to do instead of putting an attribute that says who may connect, from where or how often on a host, or null for any other attribute. An
    // event host is as invisible to every framework as the class of a Minimal API host.
    private static string? Instead(AttributeData attribute, EventTransportKind transport) =>
        // [AllowAnonymousRequest] opens a request, and is no metadata of an endpoint.
        ( AccessStatements.IsOpen(attribute) ? IgnoredAttribute.Anonymous : HostAttributes.Ignored(attribute, HostKind.MinimalApi) ) switch
        {
            IgnoredAttribute.None => null,
            _ when transport is EventTransportKind.AzureServiceBus => "remove it, as a broker decides itself who may read from it",
            IgnoredAttribute.Cors => "call RequireCors(...) in ConfigureEndpoint instead",
            IgnoredAttribute.NoCors => "call WithMetadata(new DisableCorsAttribute()) in ConfigureEndpoint instead",
            IgnoredAttribute.RateLimiting => "call RequireRateLimiting(...) in ConfigureEndpoint instead",
            IgnoredAttribute.NoRateLimiting => "call DisableRateLimiting() in ConfigureEndpoint instead",
            IgnoredAttribute.Antiforgery => "remove it, as a client only receives events",
            IgnoredAttribute.Authorization => "say who may connect with Policy, Roles or AuthenticationSchemes in its [EventHost] instead",
            IgnoredAttribute.HostName => "call RequireHost(...) in ConfigureEndpoint instead",
            IgnoredAttribute.Anonymous => "remove it, or set AllowAnonymous = true in its [EventHost] to let everyone connect",
            _ => throw new ArgumentOutOfRangeException(nameof(attribute)),
        };

    /// <summary>The host's attributes that say who may connect, from where or how often, and that nothing reads (LPAD4011).</summary>
    public static IEnumerable<AttributeData> IgnoredAttributes(INamedTypeSymbol host)
    {
        var transport = TransportOf(host);
        return host.GetAttributes().Where(attribute => !( HasEndpoint(transport) && AccessStatements.IsRule(attribute) ) && Instead(attribute, transport) is { });
    }

    /// <summary>Whether clients connect to an endpoint of the host, whose access rules are asked there.</summary>
    public static bool HasEndpoint(EventTransportKind transport) => transport is EventTransportKind.ServerSentEvents or EventTransportKind.SignalR;

    /// <summary>What carries the events of a host.</summary>
    public static EventTransportKind TransportOf(INamedTypeSymbol host) =>
        EventNames.EventHost(host) is { ConstructorArguments: [{ Value: int value }] } ? Transport(value) : EventTransportKind.Unknown;

    // ASP.NET Core never sees the class, which is static and so has no base class either: an endpoint of server-sent events has no class, and
    // SignalR reads the attributes of the generated hub. LaunchPad's access rules are asked of a client that connects.
    private static bool CanAuthorize(INamedTypeSymbol host, EventTransportKind transport, Action<DiagnosticDescriptor, Location?, object[]> report, CancellationToken cancellationToken)
    {
        var canAuthorize = true;
        var hooks = Hooks.SelectMany(name => host.GetMembers(name)).SelectMany(hook => hook.GetAttributes());
        foreach (var attribute in IgnoredAttributes(host).Concat(hooks))
        {
            if (Instead(attribute, transport) is not { } instead) continue;
            report(EventDiagnostics.HostAuthorizationIgnored, Location(attribute, cancellationToken) ?? host.Locations.FirstOrDefault(), [HostReader.AttributeName(attribute.AttributeClass!), host.Name, instead]);
            canAuthorize = false;
        }

        return canAuthorize;
    }

    // A host that lists nothing yet is one that sends.
    private static bool Sends(IReadOnlyCollection<AttributeData> listings) => listings.Count == 0 || listings.Any(listing => !EventNames.IsReceived(listing));

    private static bool HasInbox(AttributeData attribute) => Argument(attribute, "Inbox") is not false;

    /// <summary>
    ///     The DbContext a host's events are kept in and what it has for them, as a sentence names it: <c>the outbox</c>, <c>the inbox</c> or
    ///     both. Null for a host that has neither.
    /// </summary>
    public static (INamedTypeSymbol DbContext, string Tables)? EventsContext(INamedTypeSymbol host, Compilation compilation, CancellationToken cancellationToken)
    {
        if (EventNames.EventHost(host) is not { ConstructorArguments: [{ Value: int transport }] } attribute || Transport(transport) is not EventTransportKind.AzureServiceBus) return null;

        var listings = EventNames.Listings(host).ToArray();
        var tables = (Sends(listings), HasInbox(attribute) && listings.Any(EventNames.IsReceived)) switch
        {
            (true, true) => "the outbox and the inbox",
            (true, false) => "the outbox",
            (false, true) => "the inbox",
            (false, false) => null,
        };
        return tables is { } && DbContext(host, attribute, true, compilation, static (_, _, _) => { }, null, cancellationToken) is { } context ? (context, tables) : null;
    }

    // The DbContext a host names, or the only one there is: of the project, or of what it references when it has none itself.
    private static INamedTypeSymbol? DbContext(
        INamedTypeSymbol host,
        AttributeData attribute,
        bool sends,
        Compilation compilation,
        Action<DiagnosticDescriptor, Location?, object[]> report,
        Location? location,
        CancellationToken cancellationToken
    )
    {
        // Without Entity Framework Core the outbox's package isn't referenced, which is reported already.
        const string dbContextName = "Microsoft.EntityFrameworkCore.DbContext";
        if (compilation.GetTypeByMetadataName(dbContextName) is not { } dbContext) return null;
        bool IsUsable(INamedTypeSymbol type) =>
            type is { TypeKind: TypeKind.Class, IsAbstract: false, IsFileLocal: false, IsUnboundGenericType: false }
         && type.InheritsFrom(dbContextName)
         && compilation.IsSymbolAccessibleWithin(type, host);

        if (attribute.NamedArguments.FirstOrDefault(a => a.Key == "DbContext") is { Key: { }, Value.IsNull: false } setting)
        {
            // The compiler reports a type that isn't there.
            if (setting.Value.Value is not ITypeSymbol { TypeKind: not TypeKind.Error } named) return null;
            if (named is INamedTypeSymbol type && IsUsable(type)) return type;
            report(EventDiagnostics.NotADbContext, location, [host.Name, named.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)]);
            return null;
        }

        INamedTypeSymbol[] Find(IEnumerable<IAssemblySymbol> assemblies) => [.. assemblies.SelectMany(a => Types(a.GlobalNamespace, cancellationToken)).Where(t => !t.IsGenericType && IsUsable(t))];
        var found = Find([host.ContainingAssembly]);
        if (found.Length == 0)
        {
            found = Find(EntityFrameworkAssemblies(compilation, dbContext).Where(a => !SymbolEqualityComparer.Default.Equals(a, host.ContainingAssembly)));
        }

        if (found is [var only]) return only;
        report(
            sends ? EventDiagnostics.DbContextNotFound : EventDiagnostics.InboxDbContextNotFound,
            location,
            [
                host.Name,
                found.Length == 0
                    ? "neither this project nor what it references has one"
                    : $"there are several: {string.Join(", ", found.Select(t => t.ToDisplayString()).OrderBy(n => n, StringComparer.Ordinal))}",
            ]
        );
        return null;
    }

    /// <summary>The event's name on the wire: <c>[Event(Name)]</c>, or its type's name with the names of the types it is nested in before it.</summary>
    public static string WireName(INamedTypeSymbol type) =>
        EventAttribute(type) is { } attribute && Argument(attribute, "Name") is string name
            ? name
            : DefaultName(type);

    /// <summary>
    ///     The referenced assemblies that can have an application's DbContext or what makes one: those that reference Entity Framework Core. The
    ///     ones of Microsoft's own packages are to be derived from.
    /// </summary>
    public static IEnumerable<IAssemblySymbol> EntityFrameworkAssemblies(Compilation compilation, INamedTypeSymbol dbContext) =>
        compilation.SourceModule.ReferencedAssemblySymbols.Where(
            a => !a.Name.StartsWith("Microsoft.", StringComparison.Ordinal) && a.Modules.Any(m => m.ReferencedAssemblies.Any(r => r.Name == dbContext.ContainingAssembly.Name))
        );

    /// <summary>Every type of a namespace, nested ones included.</summary>
    public static IEnumerable<INamedTypeSymbol> Types(INamespaceOrTypeSymbol container, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        foreach (var member in container.GetMembers().OfType<INamespaceOrTypeSymbol>())
        {
            if (member is INamedTypeSymbol type) yield return type;
            foreach (var nested in Types(member, cancellationToken)) yield return nested;
        }
    }

    private static List<(EventListingModel Listing, LocationInfo Location)> ReadEvents(
        INamedTypeSymbol host,
        EventTransportKind transport,
        IEnumerable<AttributeData> listings,
        Compilation compilation,
        Action<DiagnosticDescriptor, Location?, object[]> report,
        IReadOnlyDictionary<string, DocumentationEntry> documentation,
        CancellationToken cancellationToken
    )
    {
        var events = new List<(EventListingModel Listing, LocationInfo Location)>();
        var sent = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var received = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        ReceivedRequests? requests = null;
        var names = new Dictionary<string, INamedTypeSymbol>(StringComparer.Ordinal);
        foreach (var listing in listings)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var listed = listing.AttributeClass!.TypeArguments[0].WithNullableAnnotation(NullableAnnotation.NotAnnotated);
            // The compiler reports a type that isn't there.
            if (listed.TypeKind == TypeKind.Error) continue;
            var location = Location(listing, cancellationToken);
            var display = listed.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
            if (NotAnEvent(listed, host, compilation) is { } reason)
            {
                report(EventDiagnostics.TypeNotAnEvent, location, [host.Name, display, reason]);
                continue;
            }

            var type = (INamedTypeSymbol)listed;
            var isReceived = EventNames.IsReceived(listing);
            if (isReceived && transport is not EventTransportKind.AzureServiceBus)
            {
                // A transport this version doesn't know is the compiler's to report.
                if (transport is not EventTransportKind.Unknown) report(EventDiagnostics.TransportReceivesNothing, location, [host.Name, display]);
                continue;
            }

            // An application can receive what it sends, so an event can be listed once each way.
            if (!( isReceived ? received : sent ).Add(type))
            {
                report(
                    EventDiagnostics.EventListedTwice,
                    location,
                    [
                        host.Name,
                        display,
                        isReceived
                            ? $"a host receives an event once, from its one subscription; keep one [Receives<{display}>]"
                            : $"one publish sends an event once to each host; keep one [Sends<{display}>], or list it on another event host for another audience or version",
                    ]
                );
                continue;
            }

            // LPAD4012, which the generators report (UnreadableSettings).
            if (Unreadable(host, listing, cancellationToken).Any()) continue;

            var version = Argument(listing, "Version") as string;
            if (version is { } && !IsVersion(version))
            {
                report(EventDiagnostics.VersionNotValid, location, [host.Name, display, version]);
                continue;
            }

            var name = WireName(type);
            if (!ValidName.IsMatch(name) || ReservedNames.Contains(name))
            {
                report(EventDiagnostics.EventNameNotValid, location, [host.Name, display, name]);
                continue;
            }

            if (transport is EventTransportKind.AzureServiceBus && !ValidTopic.IsMatch(name))
            {
                report(EventDiagnostics.TopicNameNotValid, location, [host.Name, display, name]);
                continue;
            }

            if (names.TryGetValue(name, out var first) && !SymbolEqualityComparer.Default.Equals(first, type))
            {
                report(EventDiagnostics.EventNameNotUnique, location, [host.Name, first.ToDisplayString(), type.ToDisplayString(), name]);
                continue;
            }

            // The .NET and the JavaScript client both look a method up without regard to case.
            if (transport is EventTransportKind.SignalR && names.Keys.FirstOrDefault(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)) is { } similar)
            {
                report(EventDiagnostics.EventNameDiffersOnlyInCase, location, [host.Name, names[similar].ToDisplayString(), type.ToDisplayString(), similar, name]);
                continue;
            }

            names[name] = type;
            INamedTypeSymbol? request = null;
            if (isReceived)
            {
                // Without the package there is nothing to derive from, which is reported already.
                requests ??= ReceivedRequests.Find(host, compilation, cancellationToken);
                if (requests is null) continue;
                request = requests.Single(type, out var problem);
                if (request is null)
                {
                    report(problem.Descriptor, location, [host.Name, display, problem.Detail]);
                    continue;
                }
            }

            var audience = Argument(listing, "Audience") is int value ? (OperationAudience)value : OperationAudience.Internal;
            events.Add(
                (
                    new(type.FullyQualified(), name, DocumentNames.For(audience, version), IsObsolete(type) || request is { } && IsObsolete(request))
                    {
                        Description = Documentation.Summary(type.OriginalDefinition, documentation),
                        Deprecation = Deprecation(type),
                        Request = request?.FullyQualified(),
                    },
                    LocationInfo.From(location) ?? LocationInfo.None
                )
            );
        }

        return events;
    }

    // The values of EventTransport, which EventAttributeSources declares.
    private static EventTransportKind Transport(int value) =>
        value switch
        {
            0 => EventTransportKind.ServerSentEvents,
            1 => EventTransportKind.SignalR,
            2 => EventTransportKind.AzureServiceBus,
            _ => EventTransportKind.Unknown,
        };

    private static bool IsVersion(string version) =>
        ValidVersion.Match(version) is { Success: true } match
     && ( !match.Groups["date"].Success || DateTime.TryParseExact(match.Groups["date"].Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _) );

    // Why a type can't be an event, or null when it can.
    private static string? NotAnEvent(ITypeSymbol type, INamedTypeSymbol host, Compilation compilation) =>
        type switch
        {
            not INamedTypeSymbol => "it is not a type of its own",
            { SpecialType: not SpecialType.None } or { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } => "it is a built-in type, which says nothing about what happened",
            { TypeKind: not ( TypeKind.Class or TypeKind.Struct or TypeKind.Interface ) } => "it is not a class, struct or interface",
            { IsRefLikeType: true } => "it is a ref struct, which can't be stored",
            { IsStatic: true } => "it is static, so it has no values",
            INamedTypeSymbol named when named.IsFileLocal || !compilation.IsSymbolAccessibleWithin(named, host) => "the generated code can't reach it",
            _ => null,
        };

    // RocketLaunched, or RocketsLaunched for Rockets.Launched, and ChangedOfRocket for Changed<Rocket>: as LaunchPad names a type in a JSON context.
    internal static string DefaultName(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol array) return DefaultName(array.ElementType) + "Array";
        var nesting = new Stack<string>();
        for (var current = type; current is { }; current = current.ContainingType) nesting.Push(current.Name);
        return JsonTypeInfoPropertyName.Compose(nesting, type is INamedTypeSymbol named ? named.TypeArguments.Select(DefaultName) : [], 0);
    }

    // LaunchEvents is launch, LaunchUpdates is launch-updates, and Events itself is events.
    private static string Group(string hostName) =>
        Naming.KebabCase(hostName.Length > EventsSuffix.Length && hostName.EndsWith(EventsSuffix, StringComparison.Ordinal) ? hostName[..^EventsSuffix.Length] : hostName);

    private static bool IsStaticPartial(INamedTypeSymbol host, CancellationToken cancellationToken)
    {
        if (host.ContainingType is { } || host.IsGenericType) return false;
        // Only the declarations the user wrote: the generated part is always static partial, which would make any host look right.
        var declarations = host.DeclaringSyntaxReferences
                               .Where(r => !r.SyntaxTree.IsGenerated(cancellationToken))
                               .Select(r => r.GetSyntax(cancellationToken))
                               .OfType<TypeDeclarationSyntax>()
                               .ToArray();
        return declarations.All(d => d.Modifiers.Any(SyntaxKind.PartialKeyword)) && declarations.Any(d => d.Modifiers.Any(SyntaxKind.StaticKeyword));
    }

    // [Obsolete] on the event or on a type it is nested in, both of which warn where the generated code names it.
    private static bool IsObsolete(ITypeSymbol type)
    {
        for (var current = type; current is { }; current = current.ContainingType)
        {
            if (current.GetAttributes().Any(a => a.AttributeClass.Is(KnownNames.ObsoleteAttribute))) return true;
        }

        return type is INamedTypeSymbol named && named.TypeArguments.Any(IsObsolete);
    }

    // DeprecatedAnalyzer reports a [Deprecated] that doesn't count: one without [Obsolete] (LPAD1052), or with dates that aren't valid (LPAD1053).
    private static EventDeprecationModel? Deprecation(INamedTypeSymbol type)
    {
        if (HostReader.Obsolete(type) is not { } obsolete) return null;
        var (date, sunset, link) = DeprecatedDates.Find(type) is var (deprecated, _)
                                && DeprecatedDates.Values(deprecated) is var dates
                                && DeprecatedDates.Problem(dates.Date, dates.Sunset) is null
            ? dates
            : (null, null, null);
        return new(obsolete.ConstructorArguments.FirstOrDefault().Value as string, date, sunset, link);
    }

    private static Location? Location(AttributeData attribute, CancellationToken cancellationToken) => attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation();

    private static object? Argument(AttributeData attribute, string name)
    {
        foreach (var argument in attribute.NamedArguments)
        {
            if (argument.Key == name && argument.Value.Kind != TypedConstantKind.Array) return argument.Value.Value;
        }

        return null;
    }

    private static string[] Strings(AttributeData attribute, string name)
    {
        foreach (var argument in attribute.NamedArguments)
        {
            if (argument.Key == name && argument.Value is { Kind: TypedConstantKind.Array, IsNull: false }) return [.. argument.Value.Values.Select(v => v.Value).OfType<string>()];
        }

        return [];
    }
}
