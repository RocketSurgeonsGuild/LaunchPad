using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.EntityFramework;

/// <summary>A call an application makes, whatever its configuration, when it starts.</summary>
internal readonly record struct ApplicationCall(InvocationExpressionSyntax Syntax, IMethodSymbol Method, SemanticModel Model);

/// <summary>
///     What an application registers when it starts, as far as its source says so for certain: the calls of its entry point and of its joints,
///     and of the methods they call. A call that depends on something (in an <c>if</c>, a lambda or after a <c>return</c>) is not one of them.
/// </summary>
internal static class Registrations
{
    private const string EntityFrameworkExtensions = "Microsoft.Extensions.DependencyInjection.EntityFrameworkServiceCollectionExtensions";
    private const string JointAttributes = "Joinery.Dovetail.Attributes";
    private const string Joint = "Joinery.Dovetail.Joints";

    // With one of these, Entity Framework Core's tools get the DbContext from the application's services.
    private static readonly string[] Methods = ["AddDbContext", "AddDbContextPool", "AddDbContextFactory"];

    /// <summary>
    ///     The one call that registers a DbContext in an application whose entry point applies its joints, or null when there is none, or several,
    ///     or it isn't certain.
    /// </summary>
    public static ApplicationCall? Find(INamedTypeSymbol context, Compilation compilation, CancellationToken cancellationToken)
    {
        if (compilation.GetEntryPoint(cancellationToken) is not { } entryPoint) return null;
        ApplicationCall[] program = [.. Calls(entryPoint, compilation, cancellationToken)];
        if (program.All(c => c.Method.Name != "ConfigureDovetail")) return null;

        ApplicationCall[] found =
        [
            .. program.Concat(Joints(compilation, cancellationToken).SelectMany(j => Calls(j, compilation, cancellationToken)))
                      .Where(c => Methods.Any(m => IsFor(c.Method, m, context))),
        ];
        return found is [var only] ? only : null;
    }

    /// <summary>Whether a method is one of Entity Framework Core's that registers or configures <paramref name="context" />.</summary>
    public static bool IsFor(IMethodSymbol method, string name, INamedTypeSymbol context) =>
        method.Name == name
     && method.ContainingType?.ToDisplayString() == EntityFrameworkExtensions
     && method.TypeArguments.Any(t => SymbolEqualityComparer.Default.Equals(t, context));

    /// <summary>The methods of the project's joints that an application applies. A joint for unit tests is not one.</summary>
    public static IEnumerable<IMethodSymbol> Joints(Compilation compilation, CancellationToken cancellationToken) =>
        Events.EventHostReader.Types(compilation.Assembly.GlobalNamespace, cancellationToken)
              .Where(t => t.GetAttributes().Any(a => IsAttribute(a, "DovetailExportAttribute")) && !t.GetAttributes().Any(a => IsAttribute(a, "UnitTestJointAttribute") || IsAttribute(a, "DovetailHostTypeAttribute")))
              .Where(t => t.AllInterfaces.Any(i => i.ContainingNamespace.ToDisplayString() == Joint))
              .SelectMany(t => t.GetMembers().OfType<IMethodSymbol>())
              .Where(m => m.Name.EndsWith("Register", StringComparison.Ordinal));

    /// <summary>The calls a method makes whatever happens, and those of the project's methods it calls that way.</summary>
    public static IEnumerable<ApplicationCall> Calls(IMethodSymbol method, Compilation compilation, CancellationToken cancellationToken) =>
        Calls(method, compilation, [with(SymbolEqualityComparer.Default)], cancellationToken);

    public static SemanticModel Model(Compilation compilation, SyntaxNode node) =>
#pragma warning disable RS1030 // Only for a design-time factory, of which an application has one or two.
        compilation.GetSemanticModel(node.SyntaxTree);
#pragma warning restore RS1030

    /// <summary>Whether a node of a lambda is in something of that lambda that doesn't always run. The lambdas in it do.</summary>
    public static bool IsSometimes(SyntaxNode node, AnonymousFunctionExpressionSyntax lambda) =>
        node.Ancestors().TakeWhile(a => a != lambda).Any(a => a is not AnonymousFunctionExpressionSyntax && IsConditional(a));

    private static IEnumerable<ApplicationCall> Calls(IMethodSymbol method, Compilation compilation, HashSet<ISymbol> seen, CancellationToken cancellationToken)
    {
        method = ( method.ReducedFrom ?? method ).OriginalDefinition;
        if (!seen.Add(method)) yield break;
        foreach (var reference in method.DeclaringSyntaxReferences)
        {
            var declaration = reference.GetSyntax(cancellationToken);
            var model = Model(compilation, declaration);
            // The entry point of top-level statements is the whole file.
            IEnumerable<SyntaxNode> scopes = declaration is CompilationUnitSyntax unit ? unit.Members.OfType<GlobalStatementSyntax>() : [declaration];
            foreach (var node in scopes.SelectMany(s => s.DescendantNodes(n => n == declaration || !IsConditional(n))))
            {
                cancellationToken.ThrowIfCancellationRequested();
                // What follows doesn't always run. A guard that throws is no other way through: the application doesn't start then.
                if (IsConditional(node) && node is not AnonymousFunctionExpressionSyntax and not LocalFunctionStatementSyntax && node.DescendantNodes().Any(n => n is ReturnStatementSyntax or GotoStatementSyntax or YieldStatementSyntax)) break;
                if (node is not InvocationExpressionSyntax invocation || model.GetSymbolInfo(invocation, cancellationToken).Symbol is not IMethodSymbol called) continue;
                yield return new(invocation, called, model);
                foreach (var nested in Calls(called, compilation, seen, cancellationToken)) yield return nested;
            }
        }
    }

    private static bool IsConditional(SyntaxNode node) =>
        node is IfStatementSyntax or SwitchStatementSyntax or SwitchExpressionSyntax or ConditionalExpressionSyntax or ConditionalAccessExpressionSyntax
             or WhileStatementSyntax or DoStatementSyntax or CommonForEachStatementSyntax or ForStatementSyntax or CatchClauseSyntax
             or AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax
     || node.RawKind is (int)SyntaxKind.LogicalAndExpression or (int)SyntaxKind.LogicalOrExpression or (int)SyntaxKind.CoalesceExpression or (int)SyntaxKind.CoalesceAssignmentExpression;

    private static bool IsAttribute(AttributeData attribute, string name) =>
        attribute.AttributeClass is { } type && type.Name == name && type.ContainingNamespace.ToDisplayString() == JointAttributes;
}
