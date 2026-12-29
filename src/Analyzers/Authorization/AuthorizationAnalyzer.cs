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
        if (isHost) context.RegisterCompilationEndAction(project.ReadLibraries);
    }

    // The package's types can't be loaded, but the names of the attributes and of their assembly are still there.
    private static void ReportMissingPackage(CompilationAnalysisContext context, RequestTypes requests)
    {
        foreach (var library in requests.Libraries(context.Compilation))
        {
            if (!library.Modules.Any(module => module.ReferencedAssemblies.Any(reference => reference.Name == AccessStatements.Package))) continue;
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
            if (isRequest)
            {
                ReadForeign(type, report, cancellationToken);
                if (!type.IsAbstract && !AccessStatements.IsDelivered(type)) ReadRequest(type, report);
            }

            ReadInherited(type, isRequest, report);
            ReadHandlers(type, isRequest, report, cancellationToken);
            if (BehaviorOrder.IsBefore(type, check) is { }) report(Diagnostic.Create(AuthorizationDiagnostics.BehaviorBeforeCheck, At(type), Name(type)));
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
            foreach (var library in requests.Libraries(compilation))
            {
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
                }
            }

            attached.ExceptWith(Excluded().OfType<INamedTypeSymbol>());
            foreach (var behavior in attached.Where(behavior => BehaviorOrder.IsBefore(behavior, check) is { }).OrderBy(behavior => behavior.ToDisplayString(), StringComparer.Ordinal))
            {
                context.ReportDiagnostic(Diagnostic.Create(AuthorizationDiagnostics.LibraryBehaviorBeforeCheck, Location.None, $"{behavior.ToDisplayString()} of {behavior.ContainingAssembly.Name}"));
            }
        }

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
                if (!isRule && !AccessStatements.IsOpen(attribute)) continue;
                var name = HostReader.AttributeName(attribute.AttributeClass!);
                if (isRule && AccessStatements.NameProblem(attribute) is { } problem)
                {
                    report(Diagnostic.Create(AuthorizationDiagnostics.NameNotValid, At(attribute, type, cancellationToken), name, Name(type), problem));
                }

                if (NotAsked(type, isRequest, isRule, attribute) is not { } reason) continue;
                var nested = type.GetTypeMembers().Where(requests.Contains).Where(request => !request.IsAbstract).ToArray();
                var properties = nested is [{ } only] && !AccessStatements.IsDelivered(only) ? ImmutableDictionary<string, string?>.Empty.Add(RequestProperty, only.Name) : [];
                report(Diagnostic.Create(AuthorizationDiagnostics.RuleNotAsked, At(attribute, type, cancellationToken), properties, name, Name(type), reason));
            }
        }

        // Why nothing asks a rule, or null where something does.
        private string? NotAsked(INamedTypeSymbol type, bool isRequest, bool isRule, AttributeData attribute)
        {
            // It is reported where the host is read (LPAD1058 and LPAD4011).
            if (IsReportedOnHost(type, attribute)) return null;
            if (requests.Within(type) is { } inside)
            {
                // Even for a request that derives from the class around it: the check refuses one with a rule around it.
                return $"it is on the class around {Name(inside)}, and only the rules of a request itself and of its base classes are asked; move it to the request";
            }

            if (isRequest)
            {
                return AccessStatements.IsDelivered(type) ? "only LaunchPad delivers it, and a delivery has no caller to ask about"
                    : !isRule && type.IsAbstract ? "it isn't inherited, so that every open request says so itself; put it on each of them"
                    : null;
            }

            if (AccessStatements.IsNotification(type)) return "nobody sends a notification, a handler publishes it; put the rule on the request of that handler";
            if (Handled(type).FirstOrDefault() is { } handled) return $"it is on the handler, and only the rules of the request are asked; put it on {Name(handled)}";
            // The base class of requests, some of which may be in another project.
            return  isRule && ( type is { IsAbstract: true, IsStatic: false } || _bases.Value.Contains(type.OriginalDefinition) ) 
                ?   null  
                :  isRule || type is not { IsAbstract: true, IsStatic: false } && !_bases.Value.Contains(type.OriginalDefinition)
                ? "it is no request, and the mediator asks nothing about anything else; put it on the request it is meant for, and guard an endpoint or a page with [Authorize]"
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
                    if (!IsReportedOnHost(type, attribute)) ReportForeign(attribute, Name(type), request, report, cancellationToken);
                }
            }
        }

        private void ReadHandlers(INamedTypeSymbol type, bool isRequest, Action<Diagnostic> report, CancellationToken cancellationToken)
        {
            foreach (var method in type.GetMembers().OfType<IMethodSymbol>())
            {
                foreach (var attached in method.GetAttributes()) ReadAttached(attached, report, cancellationToken);
                if (HandledBy(method) is not { } request) continue;
                foreach (var attribute in method.GetAttributes().Where(AccessStatements.IsForeign)) ReportForeign(attribute, $"the handler of {Name(request)}", type, report, cancellationToken);
            }

            if (Handled(type).FirstOrDefault() is not { } handled) return;
            foreach (var current in AccessStatements.SelfAndBases(type).Concat(AccessStatements.Around(type)))
            {
                foreach (var attribute in current.GetAttributes())
                {
                    if (AccessStatements.IsForeign(attribute) && !IsReportedOnHost(current, attribute)) ReportForeign(attribute, Name(current), type, report, cancellationToken);
                }
            }

            // A base class of handlers looks like a base class of requests until something derives from it.
            if (isRequest) return;
            foreach (var @base in AccessStatements.SelfAndBases(type).Skip(1).Where(@base => @base.IsAbstract && !requests.Contains(@base) && requests.Within(@base) is null && !Handled(@base).Any()))
            {
                foreach (var rule in @base.GetAttributes().Where(AccessStatements.IsRule))
                {
                    if (!IsFirst(rule)) continue;
                    report(
                        Diagnostic.Create(
                            AuthorizationDiagnostics.RuleNotAsked,
                            At(rule, type, cancellationToken),
                            HostReader.AttributeName(rule.AttributeClass!),
                            Name(@base),
                            $"it is on the base class of a handler, and only the rules of the request are asked; put it on {Name(handled)}"
                        )
                    );
                }
            }
        }

        // A behavior of a library that this project attaches. One of the project's own is reported where it is declared.
        private void ReadAttached(AttributeData attribute, Action<Diagnostic> report, CancellationToken cancellationToken)
        {
            if (!attribute.AttributeClass.Is("Keryx.BehaviorAttribute") || attribute.ConstructorArguments is not [{ Value: INamedTypeSymbol behavior }]) return;
            if (SymbolEqualityComparer.Default.Equals(behavior.ContainingAssembly, compilation.Assembly) || BehaviorOrder.IsBefore(behavior, check) is null) return;
            report(Diagnostic.Create(AuthorizationDiagnostics.BehaviorBeforeCheck, At(attribute, behavior, cancellationToken), Name(behavior)));
        }

        private void ReportForeign(AttributeData attribute, string on, INamedTypeSymbol found, Action<Diagnostic> report, CancellationToken cancellationToken)
        {
            if (IsFirst(attribute)) report(Diagnostic.Create(AuthorizationDiagnostics.ForeignAttribute, At(attribute, found, cancellationToken), HostReader.AttributeName(attribute.AttributeClass!), on));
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

        // LPAD4011 and LPAD1058 report what a host's transport doesn't read. What it reads is no mistake of the host's.
        private bool IsReportedOnHost(INamedTypeSymbol type, AttributeData attribute) =>
            EventNames.EventHost(type) is { } ? HostAttributes.Ignored(attribute.AttributeClass, HostKind.MinimalApi) is not IgnoredAttribute.None
            : type.GetAttributes().Any(a => a.AttributeClass.Is(KnownNames.OperationAttribute)) && HostAttributes.Ignored(attribute.AttributeClass, HostInference.Infer(type, compilation).Kind) is not IgnoredAttribute.None;

        // With the classes around it: most requests are called Request.
        private static string Name(INamedTypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);

        private static Location At(INamedTypeSymbol type) => type.Locations.FirstOrDefault(location => location.IsInSource) ?? Location.None;

        private static Location At(AttributeData attribute, INamedTypeSymbol type, CancellationToken cancellationToken) =>
            attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation() ?? At(type);
    }
}
