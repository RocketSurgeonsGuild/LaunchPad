using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

/// <summary>
///     Reads the calls after an <c>Ensure</c> or <c>EnsureEach</c>: each adds a rule, or changes the rules before it or the whole chain.
/// </summary>
internal sealed class ChainReader(FunctionContext context, RuleScope scope, RuleMethodBuilder into, ITypeSymbol memberType, RuleChain chain)
{
    public void Read(IEnumerable<InvocationExpressionSyntax> calls)
    {
        foreach (var call in calls)
        {
            var name = FunctionContext.NameOf(call);
            if (context.Model.GetSymbolInfo(call).Symbol is not IMethodSymbol symbol)
            {
                context.NotUnderstood(call, "'" + name + "' doesn't resolve to a rule");
            }
            else if (ValidationSymbols.Is(symbol.ContainingType.OriginalDefinition, ValidationSymbols.RuntimeNamespace, "IMemberRules"))
            {
                ReadMember(call, name, symbol);
            }
            else if (CheckOf(symbol.ReducedFrom ?? symbol) is { } check)
            {
                AddRule(call, symbol, check);
            }
            else
            {
                context.NotUnderstood(call, "'" + name + "' is not a rule: the extension method that declares one carries a [ValidationRule]");
            }
        }
    }

    // A call of IMemberRules itself.
    private void ReadMember(InvocationExpressionSyntax call, string name, IMethodSymbol symbol)
    {
        var only = call.ArgumentList.Arguments is [{ Expression: var expression }] ? expression : null;
        switch (name)
        {
            case "Must" or "MustAsync" when only is { } && symbol.Parameters[0].Type is INamedTypeSymbol predicate:
                AddPredicate(only, name, predicate);
                break;
            case "When" or "Unless" when only is { }:
                AddCondition(call, only, name == "Unless");
                break;
            case "WithMessage" or "WithCode" when only is { }:
                SetText(call, only, name);
                break;
            case "WithSeverity" when only is { }:
                SetSeverity(call, only, name);
                break;
            case "WithName" when only is { }:
                chain.DisplayName = context.Constant(only, name) ?? chain.DisplayName;
                break;
            case "StopOnFailure":
                chain.StopsOnFailure = true;
                break;
            case "ValidateNested" or "ValidateWith":
                SetNested(call, symbol);
                break;
            default:
                context.NotUnderstood(call, "'" + name + "' is not read by the generator");
                break;
        }
    }

    // Must and MustAsync take the value, and where the application asks for it the one that has the member before it.
    private void AddPredicate(ExpressionSyntax predicate, string name, INamedTypeSymbol type)
    {
        var isAsync = name == "MustAsync";
        var takesModel = type.TypeArguments.Length == ( isAsync ? 4 : 3 );
        string[] arguments = [.. takesModel ? [scope.Instance] : Array.Empty<string>(), chain.Value, .. isAsync ? ["__cancellationToken"] : Array.Empty<string>()];
        Add(new() { Check = context.Invoke(into, chain.Functions, predicate, arguments), IsAsync = isAsync, Code = "Must", Message = "{Name} is not valid", Manifest = name });
    }

    private void Add(ChainRule rule)
    {
        if (rule.IsAsync)
        {
            rule.Check = "await " + rule.Check + ".ConfigureAwait(false)";
            into.IsAsync = true;
        }

        chain.Rules.Add(rule);
    }

    // A condition is about every rule before it.
    private void AddCondition(InvocationExpressionSyntax call, ExpressionSyntax expression, bool negate)
    {
        var condition = ( negate ? "!" : "" ) + context.Invoke(into, chain.Functions, expression, scope.Instance);
        foreach (var rule in chain.Rules)
        {
            rule.Conditions.Add(condition);
        }

        if (into.Nested is { } && scope.Into is null) context.NotUnderstood(call, "A member validated with ValidateNested can't be under a condition yet");
    }

    private void SetText(InvocationExpressionSyntax call, ExpressionSyntax expression, string name)
    {
        if (context.Constant(expression, name) is not { } text || Last(call, name) is not { } rule) return;
        if (name == "WithMessage")
        {
            rule.Message = text;
        }
        else
        {
            rule.Code = text;
        }
    }

    private void SetSeverity(InvocationExpressionSyntax call, ExpressionSyntax expression, string name)
    {
        if (context.Number(expression, name) is not { } severity || Last(call, name) is not { } rule) return;
        rule.Severity = severity == 1 ? "Warning" : severity == 2 ? "Info" : "Error";
    }

    // The rule a call changes: the one before it.
    private ChainRule? Last(InvocationExpressionSyntax call, string name)
    {
        if (chain.Rules.Count > 0) return chain.Rules[^1];
        context.NotUnderstood(call, name + " changes the rule before it, and there is none");
        return null;
    }

    private void SetNested(InvocationExpressionSyntax call, IMethodSymbol symbol)
    {
        if (scope.Into is { } || chain.Collection is { } || chain.Member.Length == 0)
        {
            context.NotUnderstood(call, "ValidateNested is declared on a member of the type itself, with Ensure(x => x.Member): it validates a collection item by item");
            return;
        }

        var item = ValidationSymbols.ItemType(memberType);
        if (ValidationSymbols.Underlying(item ?? memberType) is not INamedTypeSymbol { SpecialType: SpecialType.None, TypeKind: TypeKind.Class or TypeKind.Struct or TypeKind.Interface } target)
        {
            context.Report(Diagnostics.NestedNotValidatable, call, chain.Member, "its type is not one a validator is written for");
            return;
        }

        var with = symbol.Name == "ValidateWith" ? symbol.TypeArguments[0] as INamedTypeSymbol : null;
        into.Nested = new(
            target.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            with?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            TargetReader.IsPublic(with ?? target),
            ReferencedValidators.For(context.Model.Compilation).Reaches(target, with),
            item is { },
            ValidationSymbols.CanBeNull(memberType),
            item is { } && ValidationSymbols.CanBeNull(item)
        );
    }

    private static RuleCheck? CheckOf(IMethodSymbol extension)
    {
        foreach (var attribute in extension.GetAttributes())
        {
            if (ValidationSymbols.Is(attribute.AttributeClass, ValidationSymbols.RulesNamespace, "ValidationRuleAttribute")
             && attribute.ConstructorArguments is [{ Value: INamedTypeSymbol container }, { Value: string method }])
            {
                return new(container.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), method);
            }
        }

        return null;
    }

    private void AddRule(InvocationExpressionSyntax call, IMethodSymbol symbol, RuleCheck check)
    {
        if (RuleArguments.Read(context, call, symbol, check, into, chain, scope.Instance) is not { } arguments) return;

        var valueType = symbol.ReceiverType is INamedTypeSymbol { TypeArguments: [_, var receiver] }
            ? receiver.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
            : "object";
        List<string> bindings = [.. arguments.Types.Prepend(valueType).Select(static z => "default(" + z + ")")];
        if (RuleBinder.Bind(context.Model, context.Position, check.Container, check.Method, bindings, out _) is not { } bound)
        {
            context.NotUnderstood(call, "no " + check.Container.Replace("global::", "") + "." + check.Method + " checks a value of that type with those arguments");
            return;
        }

        var rule = new ChainRule
        {
            Check = check.Container + "." + check.Method + "(" + string.Join(", ", arguments.Expressions.Prepend(chain.Value)) + ")",
            IsAsync = bound.IsAsync,
            Code = bound.Code,
            Message = bound.Message,
            NotPublished = arguments.NotPublished,
            Manifest = arguments.Manifest.Count == 0 ? bound.Code : bound.Code + "(" + string.Join(", ", arguments.Manifest) + ")",
        };
        for (var i = 0; i < arguments.Expressions.Count && i < bound.Placeholders.Count; i++)
        {
            if (arguments.Shown[i]) rule.Placeholders.Add((bound.Placeholders[i], arguments.Expressions[i]));
        }

        Add(rule);
    }
}
