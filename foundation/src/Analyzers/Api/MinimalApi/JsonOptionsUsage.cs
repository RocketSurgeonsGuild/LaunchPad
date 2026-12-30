using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.MinimalApi;

/// <summary>
///     What the source of a project says about its hosts, JSON options and services that its types don't. A check that runs in every application
///     looks for it only when an endpoint has a type no context declares.
/// </summary>
internal sealed class JsonOptionsUsage
{
    private const string KeepReflectionSwitch = "Rocket.Surgery.LaunchPad.AspNetCore.KeepJsonReflection";
    private const string DependencyInjection = "Microsoft.Extensions.DependencyInjection.";

    // The types registered as a service or, in a JsonConverterTypeInfoResolver, for their metadata.
    private readonly HashSet<ITypeSymbol> _registered = [with(SymbolEqualityComparer.Default)];
    private bool _appliesJoints;
    private bool _buildsPlainHosts;
    private bool _mapsDocuments;
    private bool _hidesEndpoints;

    /// <summary>
    ///     A resolver other than a context may know a type: a reflection resolver the application adds, one of its own, or ASP.NET Core's, which the
    ///     project keeps.
    /// </summary>
    public bool HasOtherResolvers { get; private set; }

    /// <summary>Some of the registered types may be those a <c>JsonConverterTypeInfoResolver</c> has the metadata of.</summary>
    public bool HasConverterResolver { get; private set; }

    /// <summary>A filter is added to something other than an endpoint the same expression maps: a group, or an endpoint in a variable.</summary>
    public bool HasSharedFilters { get; private set; }

    /// <summary>The project serves an OpenAPI document, and leaves no endpoint out of it.</summary>
    public bool DescribesEndpoints => _mapsDocuments && !_hidesEndpoints;

    public static JsonOptionsUsage Read(Compilation compilation, CancellationToken cancellationToken)
    {
        // Scalar's joint maps the documents.
        var usage = new JsonOptionsUsage { _mapsDocuments = compilation.ReferencedAssemblyNames.Any(a => a.Name == "Rocket.Surgery.LaunchPad.Scalar") };
        foreach (var tree in compilation.SyntaxTrees)
        {
            var root = tree.GetRoot(cancellationToken);
            var isGenerated = tree.IsGenerated(cancellationToken);
            // Generated code only counts for the services it registers.
            if (isGenerated && !root.DescendantNodes().Any(n => n is IdentifierNameSyntax { Identifier.ValueText: "IServiceCollection" })) continue;
            var model = new Lazy<SemanticModel>(() => compilation.GetSemanticModel(tree));
            foreach (var node in root.DescendantNodes())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (node is InvocationExpressionSyntax call) usage.ReadRegistration(call, model, cancellationToken);
                if (isGenerated) continue;
                usage.ReadHost(node);
                usage.ReadResolver(node, model, cancellationToken);
            }
        }

        return usage;
    }

    /// <summary>
    ///     Whether the host an endpoint is mapped on has LaunchPad's JSON options, as far as the source tells: the one its own member creates, or
    ///     else one of its type or its project. A project that creates both kinds of host, as tests do, doesn't tell which one another member maps
    ///     on, and neither does an application that never names the joints. A library is taken to be for an application that applies them.
    /// </summary>
    public bool CoversHostOf(SyntaxNode call, bool isApplication)
    {
        var member = Member(call).ToArray();
        if (member.Any(CreatesHost)) return member.Any(NamesJoints);
        if (isApplication && !_appliesJoints) return false;
        if (!_buildsPlainHosts || member.Any(NamesJoints)) return true;
        // Builder().Build(), where another member creates the builder
        var buildsPlainHost = member.Any(n => n is InvocationExpressionSyntax { ArgumentList.Arguments.Count: 0, Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Build" } });
        return !buildsPlainHost && call.Ancestors().OfType<TypeDeclarationSyntax>().FirstOrDefault() is { } type && type.DescendantNodes().Any(NamesJoints);
    }

    /// <summary>Whether the project registers a type, or the open generic type it is made of.</summary>
    public bool Registers(ITypeSymbol type)
    {
        var value = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;
        return _registered.Contains(type) || _registered.Contains(value) || ( value is INamedTypeSymbol { IsGenericType: true } generic && _registered.Contains(generic.ConstructUnboundGenericType()) );
    }

    private void ReadHost(SyntaxNode node)
    {
        if (NamesJoints(node))
        {
            _appliesJoints = true;
        }
        else if (CreatesHost(node))
        {
            _buildsPlainHosts = _buildsPlainHosts || !Member(node).Any(NamesJoints);
        }
        else if (node is SimpleNameSyntax { Identifier.ValueText: var name })
        {
            _mapsDocuments = _mapsDocuments || name == "MapOpenApi";
            _hidesEndpoints = _hidesEndpoints || name.StartsWith("ExcludeFromDescription", StringComparison.Ordinal);
            HasSharedFilters = HasSharedFilters || ( EndpointFilters.Adds(name) && !IsOnEndpoint(node) );
        }
    }

    private void ReadResolver(SyntaxNode node, Lazy<SemanticModel> model, CancellationToken cancellationToken)
    {
        switch (node)
        {
            case SimpleNameSyntax { Identifier.ValueText: "DefaultJsonTypeInfoResolver" or "IJsonTypeInfoResolver" or "KeepReflectionSwitch" }:
            case LiteralExpressionSyntax { Token.ValueText: KeepReflectionSwitch }:
            // context.ExceptJoint([typeof(SystemJsonTextJoint)])
            case SimpleNameSyntax { Identifier.ValueText: "SystemJsonTextJoint" } when IsExcepted(node):
                HasOtherResolvers = true;
                break;
            case SimpleNameSyntax { Identifier.ValueText: "JsonConverterTypeInfoResolver" }:
                HasConverterResolver = true;
                break;
            case AssignmentExpressionSyntax { Left: var left, Right: var right } when Name(left)?.Identifier.ValueText == "TypeInfoResolver":
                Resolves([right]);
                break;
            case AssignmentExpressionSyntax { Left: var left, Right: InitializerExpressionSyntax { Expressions: var items } } when Name(left)?.Identifier.ValueText == "TypeInfoResolverChain":
                Resolves(items);
                break;
            case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Add" or "Insert", Expression: var chain }, ArgumentList.Arguments: var arguments }
                when Name(chain)?.Identifier.ValueText == "TypeInfoResolverChain":
                Resolves(arguments.Select(a => a.Expression));
                break;
            case InvocationExpressionSyntax { ArgumentList.Arguments: var arguments } call when Name(call.Expression)?.Identifier.ValueText == "AddJsonTypeInfoResolver":
                Resolves(arguments.Select(a => a.Expression).Where(a => model.Value.GetTypeInfo(a, cancellationToken).ConvertedType.Is("System.Text.Json.Serialization.Metadata.IJsonTypeInfoResolver")));
                break;
            default:
                break;
        }

        void Resolves(IEnumerable<ExpressionSyntax> resolvers) => HasOtherResolvers = HasOtherResolvers || !resolvers.All(r => IsContext(r, model.Value, cancellationToken));
    }

    // A context, whose types JsonMetadataCoverage reads, or several of them; an index to insert one at says nothing either.
    private static bool IsContext(ExpressionSyntax resolver, SemanticModel model, CancellationToken cancellationToken)
    {
        return resolver switch
        {
            ParenthesizedExpressionSyntax { Expression: var inner } => IsContext(inner, model, cancellationToken),
            PostfixUnaryExpressionSyntax { Operand: var operand } => IsContext(operand, model, cancellationToken),
            InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Combine" }, ArgumentList.Arguments: var arguments } => arguments.All(a => IsContext(a.Expression, model, cancellationToken)),
            InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "WithAddedModifier", Expression: var modified } } => IsContext(modified, model, cancellationToken),
            LiteralExpressionSyntax => true,
            _ => model.GetTypeInfo(resolver, cancellationToken).Type is { } type
                             && ( type.SpecialType == SpecialType.System_Int32
                               || type.InheritsFrom("System.Text.Json.Serialization.JsonSerializerContext")
                               || type.Is("Rocket.Surgery.LaunchPad.Foundation.JsonConverterTypeInfoResolver") ),
        };
    }

    // services.AddSingleton(sp => sp.GetRequiredService<IOptions<Settings>>().Value) registers Settings as much as AddSingleton<Settings>() does,
    // so the compiler has to say what each call registers.
    private void ReadRegistration(InvocationExpressionSyntax call, Lazy<SemanticModel> model, CancellationToken cancellationToken)
    {
        if (Name(call.Expression) is not { } name || ( name is not GenericNameSyntax && !IsRegistration(name.Identifier.ValueText) )) return;
        var symbol = model.Value.GetSymbolInfo(call, cancellationToken);
        if (( symbol.Symbol ?? symbol.CandidateSymbols.FirstOrDefault() ) is not IMethodSymbol method) return;
        var isContainer = IsContainer(method) || name.Identifier.ValueText.StartsWith("Register", StringComparison.Ordinal);
        // An extension of something else, a host builder say, only counts for the types it is given: context.Add(rocket) registers nothing.
        if (isContainer || ( name is GenericNameSyntax && IsRegistration(name.Identifier.ValueText) )) _registered.UnionWith(method.TypeArguments);
        if (!isContainer) return;
        foreach (var node in call.ArgumentList.DescendantNodes())
        {
            var type = node switch
            {
                TypeOfExpressionSyntax typeOf => model.Value.GetTypeInfo(typeOf.Type, cancellationToken).Type,
                BaseObjectCreationExpressionSyntax creation => model.Value.GetTypeInfo(creation, cancellationToken).Type,
                _ => null,
            };
            if (type is { }) _registered.Add(type);
        }
    }

    // IServiceCollection, its extensions, and ServiceDescriptor
    private static bool IsContainer(IMethodSymbol method)
    {
        var definition = method.ReducedFrom ?? method;
        return definition.ContainingType.Is(DependencyInjection + "ServiceDescriptor")
         || IsServices(method.ReceiverType)
         || ( definition is { IsExtensionMethod: true, Parameters: [var receiver, ..] } && IsServices(receiver.Type) );

        static bool IsServices(ITypeSymbol? type) =>
            type is { } && new[] { type }.Concat(type.AllInterfaces).Any(i => i.Is(DependencyInjection + "IServiceCollection") || i is INamedTypeSymbol { MetadataName: "ICollection`1", TypeArguments: [var item] } && item.Is(DependencyInjection + "ServiceDescriptor"));
    }

    private static bool IsRegistration(string method) =>
        method.StartsWith("Add", StringComparison.Ordinal) || method.StartsWith("TryAdd", StringComparison.Ordinal) || method.StartsWith("Register", StringComparison.Ordinal) || method.StartsWith("Keyed", StringComparison.Ordinal)
     || method is "Singleton" or "Scoped" or "Transient" or "Describe" or "Replace";

    private static bool NamesJoints(SyntaxNode node) =>
        node is SimpleNameSyntax { Identifier.ValueText: "ConfigureDovetail" } || ( node is SimpleNameSyntax { Identifier.ValueText: "SystemJsonTextJoint" } && !IsExcepted(node) );

    private static bool IsExcepted(SyntaxNode joint) =>
        joint.Ancestors().Any(a => a is InvocationExpressionSyntax call && Name(call.Expression)?.Identifier.ValueText.StartsWith("Except", StringComparison.Ordinal) == true);

    // WebApplication.CreateBuilder(args), Host.CreateDefaultBuilder(args), WebApplication.Create(args), new HostBuilder()
    private static bool CreatesHost(SyntaxNode node) =>
        node switch
        {
            InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name: IdentifierNameSyntax { Identifier.ValueText: var method }, Expression: var type } } =>
                method.StartsWith("Create", StringComparison.Ordinal) && Name(type)?.Identifier.ValueText is "WebApplication" or "WebHost" or "Host",
            ObjectCreationExpressionSyntax { Type: var type } => Name(type)?.Identifier.ValueText is "HostBuilder" or "WebHostBuilder",
            _ => false,
        };

    // app.MapGet(...).WithName("status").AddEndpointFilter(...)
    private static bool IsOnEndpoint(SyntaxNode filter)
    {
        var receiver = ( filter.Parent as MemberAccessExpressionSyntax )?.Expression;
        while (receiver is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax member })
        {
            if (member.Name.Identifier.ValueText is var name && name.StartsWith("Map", StringComparison.Ordinal) && name != "MapGroup") return true;
            receiver = member.Expression;
        }

        return false;
    }

    // The nodes of the method, property or field a node is in, or of the top-level statements.
    private static IEnumerable<SyntaxNode> Member(SyntaxNode node)
    {
        foreach (var ancestor in node.Ancestors())
        {
            switch (ancestor)
            {
                case GlobalStatementSyntax { Parent: CompilationUnitSyntax unit }:
                    return unit.Members.OfType<GlobalStatementSyntax>().SelectMany(s => s.DescendantNodes());
                case MemberDeclarationSyntax and not BaseTypeDeclarationSyntax:
                    return ancestor.DescendantNodes();
                default:
                    break;
            }
        }

        return [];
    }

    private static SimpleNameSyntax? Name(ExpressionSyntax expression) =>
        expression switch
        {
            MemberAccessExpressionSyntax member => member.Name,
            MemberBindingExpressionSyntax binding => binding.Name,
            SimpleNameSyntax name => name,
            QualifiedNameSyntax qualified => qualified.Right,
            _ => null,
        };
}
