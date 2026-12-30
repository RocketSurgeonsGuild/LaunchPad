using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Patterns;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

/// <summary>A pattern no schema can state, and why.</summary>
internal sealed record UnpublishedPattern(ExpressionSyntax Expression, string Pattern, string Problem);

/// <summary>What is given to the method that checks a rule, after the value.</summary>
/// <param name="Expressions">The arguments, as they are written into the rule method.</param>
/// <param name="Types">The type of each, by which the method is chosen.</param>
/// <param name="Shown">What the message of the rule shows for each, or null for nothing.</param>
/// <param name="Manifest">The arguments as the rule manifest has them.</param>
/// <param name="NotPublished">The rule's pattern, where a schema can't state it.</param>
internal sealed record RuleArguments(List<string> Expressions, List<string> Types, List<string?> Shown, List<string> Manifest, UnpublishedPattern? NotPublished)
{
    /// <summary>The arguments of a call, or null, with a diagnostic, where a pattern isn't constant.</summary>
    public static RuleArguments? Read(FunctionContext context, InvocationExpressionSyntax call, IMethodSymbol symbol, RuleCheck check, RuleMethodBuilder into, RuleChain chain, string instance) =>
        IsPattern(symbol, check) ? ReadPattern(context, call, into) : ReadPlain(context, call, symbol, into, chain, instance);

    // A pattern written as a string. A Regex the application passes is its own, and no schema states it.
    private static bool IsPattern(IMethodSymbol symbol, RuleCheck check) =>
        check is { Method: "MatchesInTime", Container: "global::" + ValidationSymbols.RulesNamespace + ".Rule" }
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
            [null],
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
            var expression = returned is null ? argument.ToString() : context.Invoke(into, chain.Functions, argument, instance);
            read.Expressions.Add(expression);
            read.Types.Add(( returned ?? parameter ).ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
            // A message names the member the value is compared with: what that member has may be a password.
            read.Shown.Add(parameter is INamedTypeSymbol { Name: "Regex" } ? null : returned is { } && OtherMember(argument) is { } other ? ValidationSymbols.Literal(other) : expression);
            read.Manifest.Add(Stated(context, argument));
        }

        return read;
    }

    // The path of x => x.Password or x => x.Owner.Name, and null for a function that makes a value of its own.
    private static string? OtherMember(ExpressionSyntax function)
    {
        if (function is not LambdaExpressionSyntax { Body: ExpressionSyntax body } lambda || FunctionContext.ParameterNames(lambda) is not [var parameter]) return null;
        var names = new Stack<string>();
        while (body is MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression } access)
        {
            names.Push(access.Name.Identifier.ValueText);
            body = access.Expression;
        }

        return names.Count > 0 && body is IdentifierNameSyntax { Identifier.ValueText: var root } && root == parameter ? string.Join(".", names) : null;
    }

    // A constant by its value, as an attribute has it, however it is written: 0x10, 1_000 or the name of a const. One of an enumeration, whose
    // value says less than its name, and anything else as it is written.
    private static string Stated(FunctionContext context, ExpressionSyntax expression) =>
        context.Model.GetConstantValue(expression) is { HasValue: true, Value: { } value }
     && context.Model.GetTypeInfo(expression).Type?.TypeKind is not TypeKind.Enum
     && SymbolDisplay.FormatPrimitive(value, quoteStrings: true, useHexadecimalNumbers: false) is { } constant
            ? constant
            : expression.ToString();
}
