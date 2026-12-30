using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Patterns;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

/// <summary>A pattern no schema can state, and why.</summary>
internal sealed record UnpublishedPattern(ExpressionSyntax Expression, string Pattern, string Problem);

/// <summary>What is given to the method that checks a rule, after the value.</summary>
/// <param name="Expressions">The arguments, as they are written into the rule method.</param>
/// <param name="Types">The type of each, by which the method is chosen.</param>
/// <param name="Shown">Whether the message of the rule can show each.</param>
/// <param name="Manifest">The arguments as the rule manifest has them.</param>
/// <param name="NotPublished">The rule's pattern, where a schema can't state it.</param>
internal sealed record RuleArguments(List<string> Expressions, List<string> Types, List<bool> Shown, List<string> Manifest, UnpublishedPattern? NotPublished)
{
    /// <summary>The arguments of a call, or null, with a diagnostic, where a pattern isn't constant.</summary>
    public static RuleArguments? Read(FunctionContext context, InvocationExpressionSyntax call, IMethodSymbol symbol, RuleCheck check, RuleMethodBuilder into, RuleChain chain, string instance) =>
        IsPattern(symbol, check) ? ReadPattern(context, call, into) : ReadPlain(context, call, symbol, into, chain, instance);

    // A pattern written as a string. A Regex the application passes is its own, and no schema states it.
    private static bool IsPattern(IMethodSymbol symbol, RuleCheck check) =>
        check is { Method: "Matches", Container: "global::" + ValidationSymbols.RulesNamespace + ".Rule" }
     && symbol.Parameters is [{ Type.SpecialType: SpecialType.System_String }, ..];

    // The pattern is held as a Regex by the type the rules are written into: one that matches what the published pattern matches.
    private static RuleArguments? ReadPattern(FunctionContext context, InvocationExpressionSyntax call, RuleMethodBuilder into)
    {
        var arguments = call.ArgumentList.Arguments;
        if (context.Constant(arguments[0].Expression, "Matches") is not { } pattern) return null;
        if (( arguments.Count > 1 ? context.Number(arguments[1].Expression, "Matches") : 0 ) is not { } options) return null;

        var published = PublishedPattern.Read(pattern, (RegexOptions)options);
        var field = into.Method + "Pattern" + context.Fields.Count.ToString(CultureInfo.InvariantCulture);
        context.Fields.Add(
            "private static readonly global::System.Text.RegularExpressions.Regex "
          + field
          + " = new("
          + ValidationSymbols.Literal(published.Checked)
          + ", (global::System.Text.RegularExpressions.RegexOptions)"
          + ( (int)published.Options ).ToString(CultureInfo.InvariantCulture)
          + " | global::System.Text.RegularExpressions.RegexOptions.CultureInvariant, global::System.TimeSpan.FromSeconds(2));"
        );
        return new(
            [field],
            ["global::System.Text.RegularExpressions.Regex"],
            [false],
            published.Text is { } text ? [ValidationSymbols.Literal(text)] : [],
            published.Problem is { } problem ? new(arguments[0].Expression, pattern, problem) : null
        );
    }

    // What is computed from the value (a lambda, a method) is called; anything else is copied as it is written.
    private static RuleArguments ReadPlain(FunctionContext context, InvocationExpressionSyntax call, IMethodSymbol symbol, RuleMethodBuilder into, RuleChain chain, string instance)
    {
        var read = new RuleArguments([], [], [], [], null);
        foreach (var (argument, parameter) in call.ArgumentList.Arguments.Zip(symbol.Parameters, static (argument, parameter) => (argument.Expression, parameter.Type)))
        {
            var returned = ( parameter as INamedTypeSymbol )?.DelegateInvokeMethod?.ReturnType;
            read.Expressions.Add(returned is null ? argument.ToString() : context.Invoke(into, chain.Functions, argument, instance));
            read.Types.Add(( returned ?? parameter ).ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
            read.Shown.Add(parameter is not INamedTypeSymbol { Name: "Regex" });
            read.Manifest.Add(argument.ToString());
        }

        return read;
    }
}
