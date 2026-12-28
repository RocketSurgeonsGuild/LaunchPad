using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.MinimalApi;

/// <summary>
///     What the source of a project says about its JSON options and services that its types don't: read from the names the source uses, since a
///     check that runs in every application looks at every file only when it has something to report.
/// </summary>
/// <param name="AppliesJoints">The project applies LaunchPad's JSON options: it calls <c>ConfigureDovetail()</c>, or names the joint that does it.</param>
/// <param name="BuildsPlainHosts">Some member creates a host builder and doesn't apply the joints to it, so not every host has those options.</param>
/// <param name="HasOtherResolvers">
///     A resolver other than a context may know a type: a reflection resolver the application adds, one of its own, or the switch that keeps ASP.NET
///     Core's.
/// </param>
/// <param name="Registered">The types named in a call of an <c>Add</c> or <c>TryAdd</c> method, as the source writes them.</param>
/// <param name="HasConverterResolver">Some of <paramref name="Registered" /> may be types a <c>JsonConverterTypeInfoResolver</c> has the metadata of.</param>
internal sealed record JsonOptionsUsage(bool AppliesJoints, bool BuildsPlainHosts, bool HasOtherResolvers, HashSet<string> Registered, bool HasConverterResolver)
{
    private const string KeepReflectionSwitch = "Rocket.Surgery.LaunchPad.AspNetCore.KeepJsonReflection";

    public static JsonOptionsUsage Read(Compilation compilation, CancellationToken cancellationToken)
    {
        var appliesJoints = false;
        var buildsPlainHosts = false;
        var hasOtherResolvers = false;
        var hasConverterResolver = false;
        var registered = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tree in compilation.SyntaxTrees)
        {
            if (tree.IsGenerated(cancellationToken)) continue;
            foreach (var node in tree.GetRoot(cancellationToken).DescendantNodes())
            {
                switch (node)
                {
                    case { } when NamesJoints(node):
                        appliesJoints = true;
                        break;
                    case { } when CreatesHost(node):
                        buildsPlainHosts = buildsPlainHosts || !Member(node).Any(NamesJoints);
                        break;
                    case SimpleNameSyntax { Identifier.ValueText: "DefaultJsonTypeInfoResolver" or "IJsonTypeInfoResolver" or "KeepReflectionSwitch" }:
                    case LiteralExpressionSyntax { Token.ValueText: KeepReflectionSwitch }:
                        hasOtherResolvers = true;
                        break;
                    case SimpleNameSyntax { Identifier.ValueText: "JsonConverterTypeInfoResolver" }:
                        hasConverterResolver = true;
                        break;
                    case InvocationExpressionSyntax call when Name(call.Expression) is { } name && IsRegistration(name.Identifier.ValueText):
                        if (name is GenericNameSyntax generic) registered.UnionWith(generic.TypeArgumentList.Arguments.Select(Text));
                        registered.UnionWith(call.ArgumentList.DescendantNodes().Select(Named).OfType<TypeSyntax>().Select(Text));
                        break;
                    default:
                        break;
                }
            }
        }

        return new(appliesJoints, buildsPlainHosts, hasOtherResolvers, registered, hasConverterResolver);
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
        return  isApplication && !AppliesJoints 
            ?  false 
            :  !BuildsPlainHosts || ( call.Ancestors().OfType<TypeDeclarationSyntax>().FirstOrDefault() is { } type && type.DescendantNodes().Any(NamesJoints) );
    }

    private static bool NamesJoints(SyntaxNode node) => node is SimpleNameSyntax { Identifier.ValueText: "ConfigureDovetail" or "SystemJsonTextJoint" };

    // WebApplication.CreateBuilder(args), Host.CreateDefaultBuilder(args), WebApplication.Create(args), new HostBuilder()
    private static bool CreatesHost(SyntaxNode node) =>
        node switch
        {
            InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name: IdentifierNameSyntax { Identifier.ValueText: var method }, Expression: var type } } =>
                method.StartsWith("Create", StringComparison.Ordinal) && Name(type)?.Identifier.ValueText is "WebApplication" or "WebHost" or "Host",
            ObjectCreationExpressionSyntax { Type: var type } => Name(type)?.Identifier.ValueText is "HostBuilder" or "WebHostBuilder",
            _ => false,
        };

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

    /// <summary>Whether a call registers a type, named in full or by the last parts of its name.</summary>
    public bool Registers(ITypeSymbol type)
    {
        var name = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat.WithGlobalNamespaceStyle(SymbolDisplayGlobalNamespaceStyle.Omitted)).Replace(" ", "").TrimEnd('?');
        return Registered.Any(written => name == written || name.EndsWith("." + written, StringComparison.Ordinal));
    }

    private static bool IsRegistration(string method) =>
        method.StartsWith("Add", StringComparison.Ordinal) || method.StartsWith("TryAdd", StringComparison.Ordinal) || method is "Singleton" or "Scoped" or "Transient" or "Describe";

    private static SimpleNameSyntax? Name(ExpressionSyntax expression) =>
        expression switch
        {
            MemberAccessExpressionSyntax member => member.Name,
            MemberBindingExpressionSyntax binding => binding.Name,
            SimpleNameSyntax name => name,
            QualifiedNameSyntax qualified => qualified.Right,
            _ => null,
        };

    // AddSingleton(typeof(Store)), AddSingleton(new Store())
    private static TypeSyntax? Named(SyntaxNode node) =>
        node switch
        {
            TypeOfExpressionSyntax typeOf => typeOf.Type,
            ObjectCreationExpressionSyntax creation => creation.Type,
            _ => null,
        };

    private static string Text(TypeSyntax type)
    {
        var text = type.ToString().Replace(" ", "").TrimEnd('?');
        return text.StartsWith("global::", StringComparison.Ordinal) ? text["global::".Length..] : text;
    }
}
