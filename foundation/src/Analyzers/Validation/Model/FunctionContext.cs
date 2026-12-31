using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

/// <summary>What the parts that read one <c>Validate</c> share: what its code means, what was reported, and what is written beside its rule methods.</summary>
/// <param name="model">The semantic model of the function.</param>
/// <param name="position">Where the function is, for the names that are looked up from it.</param>
internal sealed class FunctionContext(SemanticModel model, int position)
{
    private int _locals;

    public SemanticModel Model { get; } = model;
    public int Position { get; } = position;
    public List<DiagnosticInfo> Diagnostics { get; } = [];

    /// <summary>The fields the rule methods use.</summary>
    public List<string> Fields { get; } = [];

    /// <summary>A number no other loop of the function has.</summary>
    public string NextLocal()
    {
        _locals++;
        return _locals.ToString(CultureInfo.InvariantCulture);
    }

    public void Report(DiagnosticDescriptor descriptor, SyntaxNode? node, params string[] arguments) =>
        Diagnostics.Add(DiagnosticInfo.Create(descriptor, node?.GetLocation(), arguments));

    public void NotUnderstood(SyntaxNode node, string reason) => Report(Validation.Diagnostics.CallNotUnderstood, node, reason);

    /// <summary>A text that has to be known when the rules are written, or null, with a diagnostic.</summary>
    public string? Constant(ExpressionSyntax expression, string method)
    {
        if (Model.GetConstantValue(expression) is { HasValue: true, Value: string text }) return text;
        Report(Validation.Diagnostics.ConstantRequired, expression, method);
        return null;
    }

    /// <summary>The same for a number or the value of an enum.</summary>
    public int? Number(ExpressionSyntax expression, string method)
    {
        if (Model.GetConstantValue(expression) is { HasValue: true, Value: int number }) return number;
        Report(Validation.Diagnostics.ConstantRequired, expression, method);
        return null;
    }

    public static string NameOf(InvocationExpressionSyntax invocation) => ( (MemberAccessExpressionSyntax)invocation.Expression ).Name.Identifier.ValueText;

    public static List<string>? ParameterNames(LambdaExpressionSyntax lambda) => lambda switch
    {
        SimpleLambdaExpressionSyntax simple => [simple.Parameter.Identifier.ValueText],
        ParenthesizedLambdaExpressionSyntax parenthesized => [.. parenthesized.ParameterList.Parameters.Select(static z => z.Identifier.ValueText)],
        _ => null,
    };

    /// <summary>
    ///     The call of what a rule is given as code. A lambda becomes a local function of the rule method, called with the arguments; anything
    ///     else (a method, a delegate) is called as it is.
    /// </summary>
    public string Invoke(RuleMethodBuilder into, List<string> functions, ExpressionSyntax expression, params string[] arguments)
    {
        if (arguments.Any(static z => z.StartsWith("__instance", StringComparison.Ordinal))) into.ReadsValue = true;
        var list = "(" + string.Join(", ", arguments) + ")";
        if (expression is not LambdaExpressionSyntax lambda || Model.GetSymbolInfo(lambda).Symbol is not IMethodSymbol symbol)
        {
            var text = expression.ToString();
            return ( expression is IdentifierNameSyntax or MemberAccessExpressionSyntax or GenericNameSyntax ? text : "(" + text + ")" ) + list;
        }

        var name = "__rule" + into.Functions.ToString(CultureInfo.InvariantCulture);
        into.Functions++;
        functions.Add(LocalFunction(name, lambda, symbol));
        return name + list;
    }

    private static string LocalFunction(string name, LambdaExpressionSyntax lambda, IMethodSymbol symbol)
    {
        var names = ParameterNames(lambda) ?? [];
        var parameters = symbol.Parameters.Select(
            (z, i) => z.Type.ToDisplayString(ValidationSymbols.Annotated) + " " + ( i < names.Count && names[i] != "_" ? Identifiers.Escape(names[i]) : "__discard" + i.ToString(CultureInfo.InvariantCulture) )
        );
        return ( lambda.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword) ? "async " : "" )
          + symbol.ReturnType.ToDisplayString(ValidationSymbols.Annotated)
          + " "
          + name
          + "("
          + string.Join(", ", parameters)
          + ")"
          + ( lambda.Body is BlockSyntax block ? "\n" + block : " => " + lambda.Body + ";" );
    }
}
