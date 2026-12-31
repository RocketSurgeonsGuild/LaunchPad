using System.Collections.Concurrent;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;
using Rocket.Surgery.LaunchPad.Analyzers.Events;

namespace Rocket.Surgery.LaunchPad.Analyzers.Authorization;

/// <summary>
///     Reports the requests nobody guards, and what looks like a guard and is none (LPAD6001 and up), in a project that references
///     <c>Rocket.Surgery.LaunchPad.Authorization</c>. In a project that doesn't, only a host with guarded requests in a library hears of it
///     (LPAD6008).
/// </summary>
/// <remarks>
///     The project's own types are read one by one, so that an editor shows a mistake as it is made. What a host finds in the assemblies it
///     references has no location, and comes at the end of the compilation. Generated code is read too: a request may be in a <c>.razor</c> file.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AuthorizationAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The property of a diagnostic that holds the rules its fix writes, one on each line.</summary>
    internal const string RulesProperty = "rules";

    /// <summary>The property of LPAD6004 that names the nested request the rule belongs on.</summary>
    internal const string RequestProperty = "request";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
    [
        AuthorizationDiagnostics.RuleMissing, AuthorizationDiagnostics.RefusalWithoutCase, AuthorizationDiagnostics.NameNotValid, AuthorizationDiagnostics.RuleNotAsked,
        AuthorizationDiagnostics.PatchWithoutRules, AuthorizationDiagnostics.CheckExcluded, AuthorizationDiagnostics.BehaviorBeforeCheck, AuthorizationDiagnostics.PackageMissing,
        AuthorizationDiagnostics.AnonymousWithRule, AuthorizationDiagnostics.ForeignAttribute, AuthorizationDiagnostics.LibraryRuleMissing, AuthorizationDiagnostics.LibraryBehaviorBeforeCheck,
        AuthorizationDiagnostics.LibraryRuleNotAsked, AuthorizationDiagnostics.LibraryForeignAttribute, AuthorizationDiagnostics.TooManyAlternatives,
        AuthorizationDiagnostics.EventHostNotGuarded, AuthorizationDiagnostics.AspNetCorePackageMissing, AuthorizationDiagnostics.EventHostRuleMissing,
    ];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(Start);
    }

    private static void Start(CompilationStartAnalysisContext context)
    {
        if (RequestTypes.Find(context.Compilation) is not { } requests) return;
        var isHost = context.Options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue("build_property.KeryxHost", out var host)
         && string.Equals(host, "true", StringComparison.OrdinalIgnoreCase);

        if (context.Compilation.GetTypesByMetadataName(AccessStatements.Check) is not [{ } check, ..])
        {
            if (isHost) context.RegisterCompilationEndAction(end => ReportMissingPackage(end, requests));
            return;
        }

        var project = new Project(context.Compilation, requests, BehaviorOrder.Of(check));
        context.RegisterSymbolAction(symbol => project.Read((INamedTypeSymbol)symbol.Symbol, symbol.ReportDiagnostic, symbol.CancellationToken), SymbolKind.NamedType);
        context.RegisterSyntaxNodeAction(project.ReadAssemblyAttributes, SyntaxKind.AttributeList);
        if (!isHost) return;
        context.RegisterCompilationEndAction(project.ReadLibraries);
        // The SDK's own word for a web application. One that only has the framework reference may be a worker.
        if (context.Options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue("build_property.UsingMicrosoftNETSdkWeb", out var web)
         && string.Equals(web, "true", StringComparison.OrdinalIgnoreCase)
         && context.Compilation.GetTypesByMetadataName(AccessStatements.RequireAccessOf).IsEmpty)
        {
            context.RegisterCompilationEndAction(ReportMissingAspNetCorePackage);
        }
    }

    private static void ReportMissingAspNetCorePackage(CompilationAnalysisContext context)
    {
        // An application may say itself who the caller is, or a library for it.
        var others = context.Compilation.SourceModule.ReferencedAssemblySymbols.Where(
            library => !library.Name.StartsWith("Rocket.Surgery.LaunchPad.", StringComparison.Ordinal) && RequestTypes.References(library, AccessStatements.Package)
        );
        if (others.Prepend(context.Compilation.Assembly).SelectMany(assembly => EventHostReader.Types(assembly.GlobalNamespace, context.CancellationToken)).Any(AccessStatements.SaysWhoTheCallerIs)) return;
        context.ReportDiagnostic(Diagnostic.Create(AuthorizationDiagnostics.AspNetCorePackageMissing, Location.None));
    }

    // The package's types can't be loaded, but the names of the attributes and of their assembly are still there.
    private static void ReportMissingPackage(CompilationAnalysisContext context, RequestTypes requests)
    {
        // Most applications end here. The rules may come from a base class of another library, so each library is read as soon as one has them.
        if (!context.Compilation.SourceModule.ReferencedAssemblySymbols.Any(library => RequestTypes.References(library, AccessStatements.Package))) return;
        foreach (var library in requests.Libraries(context.Compilation))
        {
            var guarded = EventHostReader
                         .Types(library.GlobalNamespace, context.CancellationToken)
                         .Where(type => requests.Contains(type) && AccessStatements.SelfAndBases(type).Any(current => current.GetAttributes().Any(IsFromPackage)))
                         .Select(type => type.ToDisplayString())
                         .Take(4)
                         .ToArray();
            if (guarded.Length == 0) continue;
            var names = string.Join(", ", guarded.Take(3)) + ( guarded.Length > 3 ? " and others" : "" );
            context.ReportDiagnostic(Diagnostic.Create(AuthorizationDiagnostics.PackageMissing, Location.None, library.Name, names));
        }

        static bool IsFromPackage(AttributeData attribute) =>
            attribute.AttributeClass is { ContainingAssembly.Name: { } assembly } type && assembly.StartsWith(AccessStatements.Package, StringComparison.Ordinal) && !AccessStatements.IsOpen(attribute);
    }

    /// <summary>What one compilation declares.</summary>
    private sealed class Project(Compilation compilation, RequestTypes requests, BehaviorOrder check)
    {
        // An attribute of a base class or of a class around several requests is found once for each of them.
        private readonly ConcurrentDictionary<(SyntaxTree, TextSpan), byte> _reported = new();
        private readonly Lazy<ImmutableHashSet<ISymbol>> _bases = new(
            () => EventHostReader
                 .Types(compilation.Assembly.GlobalNamespace, CancellationToken.None)
                 .Where(requests.Contains)
                 .SelectMany(request => AccessStatements.SelfAndBases(request).Skip(1))
                 .Select(type => type.OriginalDefinition)
                 .ToImmutableHashSet<ISymbol>(SymbolEqualityComparer.Default)
        );

        public void Read(INamedTypeSymbol type, Action<Diagnostic> report, CancellationToken cancellationToken)
        {
            if (type.TypeKind is not ( TypeKind.Class or TypeKind.Struct )) return;
            var isRequest = requests.Contains(type);
            ReadStatements(type, isRequest, report, cancellationToken);
            ReadEventHost(type, report, cancellationToken);
            if (isRequest)
            {
                ReadForeign(type, report, cancellationToken);
                if (!type.IsAbstract && !AccessStatements.IsDelivered(type)) ReadRequest(type, report);
            }

            ReadInherited(type, isRequest, report);
            ReadHandlers(type, isRequest, report, cancellationToken);
            if (IsBeforeCheck(type)) report(Diagnostic.Create(AuthorizationDiagnostics.BehaviorBeforeCheck, At(type), Name(type)));
        }

        /// <summary>The exclusion of the check, and behaviors of a library that are attached to the assembly.</summary>
        public void ReadAssemblyAttributes(SyntaxNodeAnalysisContext context)
        {
            var list = (AttributeListSyntax)context.Node;
            if (!( list.Target?.Identifier.IsKind(SyntaxKind.AssemblyKeyword) ?? false )) return;
            foreach (var attribute in compilation.Assembly.GetAttributes())
            {
                if (attribute.ApplicationSyntaxReference is not { } written || written.SyntaxTree != list.SyntaxTree || !list.Span.Contains(written.Span)) continue;
                var location = written.GetSyntax(context.CancellationToken).GetLocation();
                if (attribute.AttributeClass.Is("Keryx.ExcludeBehaviorAttribute") && attribute.ConstructorArguments is [{ Value: ITypeSymbol excluded }] && excluded.Is(AccessStatements.Check))
                {
                    context.ReportDiagnostic(Diagnostic.Create(AuthorizationDiagnostics.CheckExcluded, location));
                }

                ReadAttached(attribute, context.ReportDiagnostic, context.CancellationToken);
            }
        }

        /// <summary>What a host sends and runs that its libraries declare. A library built without the analyzers reported nothing.</summary>
        public void ReadLibraries(CompilationAnalysisContext context)
        {
            var attached = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
            var misplaced = new HashSet<(string Attribute, string On)>();
            foreach (var library in requests.Libraries(compilation))
            {
                attached.UnionWith(library.GetAttributes().Select(AttachedBy).OfType<INamedTypeSymbol>());
                foreach (var type in EventHostReader.Types(library.GlobalNamespace, context.CancellationToken))
                {
                    if (requests.Contains(type) && !type.IsAbstract && !AccessStatements.IsDelivered(type) && AccessStatements.OpenOf(type) is null && AccessStatements.Rules(type).IsEmpty)
                    {
                        context.ReportDiagnostic(
                            Diagnostic.Create(
                                AuthorizationDiagnostics.LibraryRuleMissing,
                                Location.None,
                                type.ToDisplayString(),
                                $"it is declared in {library.Name}, which has to add one, or [AllowAnonymousRequest] if anyone may send it"
                            )
                        );
                    }

                    if (type.GetAttributes().Concat(type.GetMembers().OfType<IMethodSymbol>().SelectMany(method => method.GetAttributes())).Any(a => a.AttributeClass.Is("Keryx.GlobalBehaviorAttribute"))) attached.Add(type);
                    // Keryx writes down the behaviors of each handler of a library, on the handler's class or on one it generates.
                    attached.UnionWith(
                        type
                           .GetAttributes()
                           .Where(a => a.AttributeClass.Is("Keryx.Internal.KeryxHandlerAttribute"))
                           .SelectMany(a => a.NamedArguments)
                           .Where(argument => argument is { Key: "Behaviors", Value: { Kind: TypedConstantKind.Array, IsNull: false } })
                           .SelectMany(argument => argument.Value.Values)
                           .Select(value => value.Value)
                           .OfType<INamedTypeSymbol>()
                    );
                    ReadLibraryHandler(type, misplaced, context);
                }
            }

            foreach (var behavior in attached.Where(IsBeforeCheck).OrderBy(behavior => behavior.ToDisplayString(), StringComparer.Ordinal))
            {
                context.ReportDiagnostic(Diagnostic.Create(AuthorizationDiagnostics.LibraryBehaviorBeforeCheck, Location.None, $"{behavior.ToDisplayString()} of {behavior.ContainingAssembly.Name}"));
            }
        }

        // An attribute that looks like protection and lets an open request run. One around the request itself makes the check refuse it.
        private void ReadLibraryHandler(INamedTypeSymbol type, HashSet<(string Attribute, string On)> reported, CompilationAnalysisContext context)
        {
            // The handler's method is private, and missing where the library was compiled against as a reference assembly.
            if (type.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is("Keryx.Internal.KeryxHandlerAttribute")) is not { ConstructorArguments: [{ Value: INamedTypeSymbol handled }, ..] } || !requests.Contains(handled)) return;
            foreach (var current in Concerning(type).Where(current => !requests.Contains(current) && requests.Within(current) is null))
            {
                foreach (var attribute in current.GetAttributes())
                {
                    var isRule = AccessStatements.IsRule(attribute);
                    // ASP.NET Core reads what the base of a page or a controller around the handler has.
                    if (!isRule && ( !AccessStatements.IsForeign(attribute) || !AccessStatements.SelfAndBases(type).Concat(AccessStatements.Around(type)).Contains(current, SymbolEqualityComparer.Default) )) continue;
                    var name = HostReader.AttributeName(attribute.AttributeClass!);
                    var on = $"{current.ToDisplayString()} of {current.ContainingAssembly.Name}";
                    if (!reported.Add((name, on))) continue;
                    context.ReportDiagnostic(
                        isRule
                            ? Diagnostic.Create(AuthorizationDiagnostics.LibraryRuleNotAsked, Location.None, name, on, $"it is on a handler, and only the rules of the request are asked; it belongs on {handled.ToDisplayString()}")
                            : Diagnostic.Create(AuthorizationDiagnostics.LibraryForeignAttribute, Location.None, name, on, AuthorizationDiagnostics.ForeignOnRequest)
                    );
                }
            }
        }

        private bool IsBeforeCheck(INamedTypeSymbol behavior) =>
            BehaviorOrder.IsBefore(behavior, check) is { } && !Excluded().Any(excluded => SymbolEqualityComparer.Default.Equals(excluded, behavior));

        // What the application takes out of its pipelines.
        private IEnumerable<ITypeSymbol> Excluded() =>
            compilation.Assembly.GetAttributes()
                       .Where(a => a.AttributeClass.Is("Keryx.ExcludeBehaviorAttribute"))
                       .Select(a => a.ConstructorArguments is [{ Value: ITypeSymbol excluded }] ? excluded : null)
                       .OfType<ITypeSymbol>();

        // The rules written on a type itself: whether they name something, and whether anything asks them there.
        private void ReadStatements(INamedTypeSymbol type, bool isRequest, Action<Diagnostic> report, CancellationToken cancellationToken)
        {
            foreach (var attribute in type.GetAttributes())
            {
                var isRule = AccessStatements.IsRule(attribute);
                var isIdentity = AccessStatements.IsServiceIdentity(attribute);
                if (!isRule && !isIdentity && !AccessStatements.IsOpen(attribute)) continue;
                var name = HostReader.AttributeName(attribute.AttributeClass!);
                if (!AccessStatements.IsOpen(attribute) && AccessStatements.NameProblem(attribute) is { } problem)
                {
                    report(Diagnostic.Create(AuthorizationDiagnostics.NameNotValid, At(attribute, type, cancellationToken), name, Name(type), problem));
                }

                if (isIdentity)
                {
                    var unused = !AccessStatements.IsDelivered(type) ? "only the handler of a received event runs as it; put it on a type derived from Received<TEvent>, and give other work a scope opened with a ServiceIdentity"
                        : type.IsAbstract ? "it isn't inherited, so that every received event names its own; put it on each of them"
                        : null;
                    if (unused is { }) report(Diagnostic.Create(AuthorizationDiagnostics.RuleNotAsked, At(attribute, type, cancellationToken), name, Name(type), unused));
                    continue;
                }

                if (NotAsked(type, isRequest, isRule, attribute) is not { } reason) continue;
                var nested = type.GetTypeMembers().Where(requests.Contains).Where(request => !request.IsAbstract).ToArray();
                // The rule stays on an event host, whose endpoint asks it.
                var properties = !EventHostReader.HasEndpoint(EventHostReader.TransportOf(type)) && nested is [{ } only] && !AccessStatements.IsDelivered(only) ? ImmutableDictionary<string, string?>.Empty.Add(RequestProperty, only.Name) : [];
                report(Diagnostic.Create(AuthorizationDiagnostics.RuleNotAsked, At(attribute, type, cancellationToken), properties, name, Name(type), reason));
            }
        }

        // Who may connect to a host with an endpoint. A library's own is left alone, as an application can't change it.
        private void ReadEventHost(INamedTypeSymbol type, Action<Diagnostic> report, CancellationToken cancellationToken)
        {
            if (!EventHostReader.HasEndpoint(EventHostReader.TransportOf(type)) || EventNames.EventHost(type) is not { } host) return;
            var rules = AccessStatements.Rules(type);
            if (rules is [{ Attribute: { } rule }, ..])
            {
                if (compilation.GetTypeByMetadataName(AccessStatements.EventHostAccess) is null)
                {
                    report(Diagnostic.Create(AuthorizationDiagnostics.EventHostNotGuarded, At(rule, type, cancellationToken), type.Name, AccessStatements.ShortText(rule)));
                }

                ReadAlternatives(type, rules, report);
                return;
            }

            // An attribute that nothing reads is reported itself (LPAD4011).
            var isStated = host.NamedArguments.Any(setting => setting is { Key: "Policy" or "Roles" or "AuthenticationSchemes" } or { Key: "AllowAnonymous", Value.Value: not false });
            if (!isStated && !EventHostReader.IgnoredAttributes(type).Any()) report(Diagnostic.Create(AuthorizationDiagnostics.EventHostRuleMissing, At(type), type.Name));
        }

        private static void ReadAlternatives(INamedTypeSymbol type, ImmutableArray<Stated> rules, Action<Diagnostic> report)
        {
            if (!ScopeAlternatives.Of(rules.Select(rule => AccessStatements.Model(rule.Attribute))).IsCut) return;
            report(Diagnostic.Create(AuthorizationDiagnostics.TooManyAlternatives, At(type), Name(type), ScopeAlternatives.Most));
        }

        // Why nothing asks a rule, or null where something does.
        private string? NotAsked(INamedTypeSymbol type, bool isRequest, bool isRule, AttributeData attribute)
        {
            // It is reported where the host is read (LPAD1058 and LPAD4011).
            if (IsReportedOnHost(type, attribute)) return null;
            if (requests.Within(type) is { } inside)
            {
                if (isRule && EventHostReader.HasEndpoint(EventHostReader.TransportOf(type)))
                {
                    return $"{Name(inside)} is inside the event host, and a request with a rule around it is refused; move the request out of the host";
                }

                // Even for a request that derives from the class around it: the check refuses one with a rule around it.
                return $"it is on the class around {Name(inside)}, and only the rules of a request itself and of its base classes are asked; move it to the request";
            }

            // Its endpoint asks it.
            if (isRule && EventHostReader.HasEndpoint(EventHostReader.TransportOf(type))) return null;
            if (isRequest)
            {
                return AccessStatements.IsDelivered(type) ? "only LaunchPad delivers it, and a delivery has no caller to ask about"
                    : !isRule && type.IsAbstract ? "it isn't inherited, so that every open request says so itself; put it on each of them"
                    : null;
            }

            if (AccessStatements.IsNotification(type)) return "nobody sends a notification, a handler publishes it; put the rule on the request of that handler";
            if (Handled(type).FirstOrDefault() is { } handled) return $"it is on the handler, and only the rules of the request are asked; put it on {Name(handled)}";
            // The base class of requests, some of which may be in another project.
            var isBase = type is { IsAbstract: true, IsStatic: false } || _bases.Value.Contains(type.OriginalDefinition);
            return !isBase ? "it is no request, and the mediator asks nothing about anything else; put it on the request it is meant for, and guard an endpoint or a page with [Authorize]"
                : isRule ? null
                : "it isn't inherited, so that every open request says so itself; put it on each of them";
        }

        // The rules of a base class, on a type whose rules nothing asks.
        private static void ReadInherited(INamedTypeSymbol type, bool isRequest, Action<Diagnostic> report)
        {
            if (type.IsAbstract) return;
            var reason = AccessStatements.IsDelivered(type) ? "only LaunchPad delivers it, and a delivery has no caller to ask about"
                : !isRequest && AccessStatements.IsNotification(type) ? "nobody sends a notification, a handler publishes it"
                : null;
            if (reason is null || AccessStatements.Rules(type).FirstOrDefault(rule => !SymbolEqualityComparer.Default.Equals(rule.On, type)) is not { Attribute: { } inherited, On: { } on }) return;
            report(Diagnostic.Create(AuthorizationDiagnostics.RuleNotAsked, At(type), HostReader.AttributeName(inherited.AttributeClass!), Name(type), $"it comes from {Name(on)}, but {reason}"));
        }

        private void ReadRequest(INamedTypeSymbol request, Action<Diagnostic> report)
        {
            var rules = AccessStatements.Rules(request);
            var open = AccessStatements.OpenOf(request);
            if (rules.IsEmpty && open is null && !HasOtherMistake(request))
            {
                report(Diagnostic.Create(AuthorizationDiagnostics.RuleMissing, At(request), Name(request), "add one to it or to a base class, or [AllowAnonymousRequest] if anyone may send it"));
            }

            if (open is { } && rules is [{ } first, ..])
            {
                report(
                    Diagnostic.Create(
                        AuthorizationDiagnostics.AnonymousWithRule,
                        At(open, request, CancellationToken.None),
                        Name(request),
                        AccessStatements.ShortText(first.Attribute),
                        SymbolEqualityComparer.Default.Equals(first.On, request) ? "" : $" of its base class {Name(first.On)}"
                    )
                );
            }

            ReadAlternatives(request, rules, report);

            if (!rules.IsEmpty && RefusalCases.ResponseOf(request) is { } response && RefusalCases.Read(response) is not { Unauthorized: { }, Forbidden: { } })
            {
                var answer = RefusalCases.Read(response) is { } ? "add the cases Unauthorized and Forbidden to it" : "answer with a union that has the cases Unauthorized and Forbidden";
                report(
                    Diagnostic.Create(AuthorizationDiagnostics.RefusalWithoutCase, At(request), Name(request), response.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat), answer)
                );
            }

            foreach (var full in request.AllInterfaces.Where(i => i.Is("Rocket.Surgery.LaunchPad.Foundation.IPropertyTracking`1")).Select(i => i.TypeArguments[0]).OfType<INamedTypeSymbol>())
            {
                if (!requests.Contains(full) || AccessStatements.MissingFrom(rules, AccessStatements.Rules(full)) is not { IsEmpty: false } missing) continue;
                report(
                    Diagnostic.Create(
                        AuthorizationDiagnostics.PatchWithoutRules,
                        At(request),
                        ImmutableDictionary<string, string?>.Empty.Add(RulesProperty, string.Join("\n", missing.Select(rule => AccessStatements.Text(rule.Attribute)))),
                        Name(request),
                        Name(full),
                        string.Join(" and ", missing.Select(rule => $"[{AccessStatements.ShortText(rule.Attribute)}]"))
                    )
                );
            }
        }

        // An attribute that says who may send the request, in the wrong place or of the wrong kind, is reported itself.
        private static bool HasOtherMistake(INamedTypeSymbol request) =>
            AccessStatements.SelfAndBases(request).Concat(request.AllInterfaces).Any(type => type.GetAttributes().Any(AccessStatements.IsForeign))
         || AccessStatements.Around(request).Any(type => type.GetAttributes().Any(a => AccessStatements.IsForeign(a) || AccessStatements.IsRule(a) || AccessStatements.IsOpen(a)));

        // What ASP.NET Core or HotChocolate would read at an endpoint, on a request or around it.
        private void ReadForeign(INamedTypeSymbol request, Action<Diagnostic> report, CancellationToken cancellationToken)
        {
            foreach (var type in AccessStatements.SelfAndBases(request).Concat(request.AllInterfaces).Concat(AccessStatements.Around(request)))
            {
                foreach (var attribute in type.GetAttributes().Where(AccessStatements.IsForeign))
                {
                    if (!IsReportedOnHost(request, attribute)) ReportForeign(attribute, Name(type), request, report, cancellationToken);
                }
            }
        }

        // A notification has no caller to ask about. The class around it or its handler is left alone: ASP.NET Core reads the attributes of a
        // page or a controller, and a notification that is published there runs all the same.
        private void ReadNotification(INamedTypeSymbol type, Action<Diagnostic> report, CancellationToken cancellationToken)
        {
            var methods = type.GetMembers().OfType<IMethodSymbol>().Where(IsNotificationHandler).ToArray();
            foreach (var method in methods)
            {
                foreach (var attribute in method.GetAttributes().Where(AccessStatements.IsForeign)) Report(attribute, $"a notification handler of {Name(type)}");
            }

            if (methods.Length == 0 && !AccessStatements.IsNotification(type)) return;
            foreach (var current in AccessStatements.SelfAndBases(type))
            {
                foreach (var attribute in current.GetAttributes().Where(AccessStatements.IsForeign))
                {
                    if (!IsReportedOnHost(type, attribute)) Report(attribute, Name(current));
                }
            }

            void Report(AttributeData attribute, string on) => ReportForeign(attribute, on, type, report, cancellationToken, AuthorizationDiagnostics.ForeignOnNotification);
        }

        private static bool IsNotificationHandler(IMethodSymbol method) =>
            method is { MethodKind: MethodKind.Ordinary, Name: "Handle" or "HandleAsync" } && method.Parameters.Any(parameter => parameter.Type is INamedTypeSymbol type && AccessStatements.IsNotification(type));

        private void ReadHandlers(INamedTypeSymbol type, bool isRequest, Action<Diagnostic> report, CancellationToken cancellationToken)
        {
            foreach (var method in type.GetMembers().OfType<IMethodSymbol>())
            {
                foreach (var attached in method.GetAttributes()) ReadAttached(attached, report, cancellationToken);
                if (HandledBy(method) is not { } request) continue;
                foreach (var attribute in method.GetAttributes().Where(AccessStatements.IsForeign)) ReportForeign(attribute, $"the handler of {Name(request)}", type, report, cancellationToken);
            }

            ReadNotification(type, report, cancellationToken);
            if (Handled(type).FirstOrDefault() is not { } handled) return;
            foreach (var current in AccessStatements.SelfAndBases(type).Concat(AccessStatements.Around(type)))
            {
                foreach (var attribute in current.GetAttributes())
                {
                    if (AccessStatements.IsForeign(attribute) && !IsReportedOnHost(type, attribute)) ReportForeign(attribute, Name(current), type, report, cancellationToken);
                }
            }

            if (isRequest) return;
            foreach (var current in Concerning(type).Skip(1).Where(HasSilentRule))
            {
                ReportNotAsked(current, type, $"it is on a base class of a handler or on a class around one, and only the rules of the request are asked; put it on {Name(handled)}", report, cancellationToken);
            }
        }

        // A class whose rules are not reported where they are written: an abstract one, which can be the base of requests in another project, and
        // one of a library. A handler that has it shows that someone means it as protection, also where requests derive from it too.
        private bool HasSilentRule(INamedTypeSymbol type) =>
            !requests.Contains(type)
         && requests.Within(type) is null
         && !Handled(type).Any()
         && !AccessStatements.IsNotification(type)
         && ( type is { IsAbstract: true, IsStatic: false } || !SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, compilation.Assembly) )
         && type.GetAttributes().Any(AccessStatements.IsRule);

        private void ReportNotAsked(INamedTypeSymbol on, INamedTypeSymbol found, string reason, Action<Diagnostic> report, CancellationToken cancellationToken)
        {
            foreach (var rule in on.GetAttributes().Where(AccessStatements.IsRule).Where(rule => !IsReportedOnHost(found, rule)).Where(IsFirst))
            {
                report(Diagnostic.Create(AuthorizationDiagnostics.RuleNotAsked, At(rule, found, cancellationToken), HostReader.AttributeName(rule.AttributeClass!), Name(on), reason));
            }
        }

        // The classes someone may write an attribute on who means a handler.
        private static IEnumerable<INamedTypeSymbol> Concerning(INamedTypeSymbol handler) =>
            AccessStatements.SelfAndBases(handler).Concat(AccessStatements.Around(handler).SelectMany(AccessStatements.SelfAndBases));

        // A behavior of a library that this project attaches. One of the project's own is reported where it is declared.
        private void ReadAttached(AttributeData attribute, Action<Diagnostic> report, CancellationToken cancellationToken)
        {
            if (AttachedBy(attribute) is not { } behavior || SymbolEqualityComparer.Default.Equals(behavior.ContainingAssembly, compilation.Assembly) || !IsBeforeCheck(behavior)) return;
            report(Diagnostic.Create(AuthorizationDiagnostics.BehaviorBeforeCheck, At(attribute, behavior, cancellationToken), Name(behavior)));
        }

        private static INamedTypeSymbol? AttachedBy(AttributeData attribute) =>
            attribute.AttributeClass.Is("Keryx.BehaviorAttribute") && attribute.ConstructorArguments is [{ Value: INamedTypeSymbol behavior }] ? behavior : null;

        private void ReportForeign(AttributeData attribute, string on, INamedTypeSymbol found, Action<Diagnostic> report, CancellationToken cancellationToken, string advice = AuthorizationDiagnostics.ForeignOnRequest)
        {
            if (IsFirst(attribute)) report(Diagnostic.Create(AuthorizationDiagnostics.ForeignAttribute, At(attribute, found, cancellationToken), HostReader.AttributeName(attribute.AttributeClass!), on, advice));
        }

        // An attribute of a referenced assembly is reported on each type of the project it concerns.
        private bool IsFirst(AttributeData attribute) => attribute.ApplicationSyntaxReference is not { } written || _reported.TryAdd((written.SyntaxTree, written.Span), 0);

        private IEnumerable<INamedTypeSymbol> Handled(INamedTypeSymbol type) => type.GetMembers().OfType<IMethodSymbol>().Select(HandledBy).OfType<INamedTypeSymbol>();

        // The request a method handles, as Keryx finds it: by its name, and the one parameter that is a request.
        private INamedTypeSymbol? HandledBy(IMethodSymbol method) =>
            method is { MethodKind: MethodKind.Ordinary, Name: "Handle" or "HandleAsync" }
         && method.Parameters.Select(parameter => parameter.Type).OfType<INamedTypeSymbol>().Where(requests.Contains).ToArray() is [{ } request]
                ? request
                : null;

        // LPAD4011 and LPAD1058 report what a host's transport doesn't read, also on a class the host derives from. What it reads is no mistake of the
        // host's.
        private bool IsReportedOnHost(INamedTypeSymbol type, AttributeData attribute) =>
            AccessStatements.Around(type).Prepend(type).Any(host => IgnoredByHost(host).Contains(attribute));

        private IEnumerable<AttributeData> IgnoredByHost(INamedTypeSymbol host)
        {
            if (EventNames.EventHost(host) is { }) return EventHostReader.IgnoredAttributes(host);
            var operations = host.GetAttributes().Where(a => a.AttributeClass.Is(KnownNames.OperationAttribute)).ToArray();
            return operations is [] ? [] : HostReader.IgnoredAttributes(host, HostInference.Infer(host, compilation).Kind, operations).Select(ignored => ignored.Attribute);
        }

        // With the classes around it: most requests are called Request.
        private static string Name(INamedTypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);

        private static Location At(INamedTypeSymbol type) => type.Locations.FirstOrDefault(location => location.IsInSource) ?? Location.None;

        private static Location At(AttributeData attribute, INamedTypeSymbol type, CancellationToken cancellationToken) =>
            attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation() ?? At(type);
    }
}
