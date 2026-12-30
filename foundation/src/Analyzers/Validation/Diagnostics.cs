using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation;

/// <summary>
///     The diagnostics of LaunchPad's validation: LPAD3001 and up are what the analyzers report, LPAD3101 and up are what the generator can't
///     write a validator for.
/// </summary>
internal static class Diagnostics
{
    public const string Category = "LaunchPad.Validation";

    public static readonly DiagnosticDescriptor NestedValidationNotDecided = new(
        "LPAD3001",
        "A member whose type has rules is not validated",
        "'{0}' is a {1}, which has rules, but they are not applied here: add [ValidateNested] to validate it, or [SkipValidation] to say it is deliberate",
        Category,
        DiagnosticSeverity.Warning,
        true
    );

    public static readonly DiagnosticDescriptor ValidateMissing = new(
        "LPAD3002",
        "A rule on a member of a type that is not validated",
        "'{0}' has a rule on '{1}', but it does not say [Validate], so the rule is not checked: add [Validate] to the type",
        Category,
        DiagnosticSeverity.Warning,
        true
    );

    public static readonly DiagnosticDescriptor GenericType = new(
        "LPAD3101",
        "A generic type can't be validated yet",
        "'{0}' has rules, but it is generic or inside a generic type, which the generator doesn't write a validator for yet",
        Category,
        DiagnosticSeverity.Error,
        true
    );

    public static readonly DiagnosticDescriptor NotAccessible = new(
        "LPAD3102",
        "The generated validator can't reach it",
        "{0} must be public or internal for its rules to be checked: the generated validator is a class of its own",
        Category,
        DiagnosticSeverity.Error,
        true
    );

    public static readonly DiagnosticDescriptor RuleDoesNotApply = new(
        "LPAD3103",
        "The rule doesn't apply to the member",
        "[{0}] can't be checked on '{1}', which is of type {2}: {3}",
        Category,
        DiagnosticSeverity.Error,
        true
    );

    public static readonly DiagnosticDescriptor UnsupportedDataAnnotation = new(
        "LPAD3104",
        "The attribute is not compiled into the validator",
        "[{0}] on '{1}' is not checked by the generated validator: {2}",
        Category,
        DiagnosticSeverity.Warning,
        true
    );

    public static readonly DiagnosticDescriptor InvalidArgument = new(
        "LPAD3105",
        "The rule's argument is not valid",
        "[{0}] on '{1}': {2}",
        Category,
        DiagnosticSeverity.Error,
        true
    );

    public static readonly DiagnosticDescriptor NestedNotValidatable = new(
        "LPAD3106",
        "The member can't be validated with a validator",
        "'{0}' is marked for nested validation, but {1}",
        Category,
        DiagnosticSeverity.Error,
        true
    );

    public static readonly DiagnosticDescriptor StatementNotAllowed = new(
        "LPAD3107",
        "A Validate body may only call the builder",
        "This is not a call on '{0}': a Validate body is read at build time and never runs, so it can only declare rules",
        Category,
        DiagnosticSeverity.Error,
        true
    );

    public static readonly DiagnosticDescriptor CallNotUnderstood = new(
        "LPAD3108",
        "The generator can't read this rule",
        "{0}",
        Category,
        DiagnosticSeverity.Error,
        true
    );

    public static readonly DiagnosticDescriptor MustBePartial = new(
        "LPAD3109",
        "The type that declares rules must be partial",
        "'{0}' must be partial, and public or internal, and not generic: the rules its Validate declares are written into it",
        Category,
        DiagnosticSeverity.Error,
        true
    );

    public static readonly DiagnosticDescriptor TargetNotSupported = new(
        "LPAD3110",
        "Rules can't be declared for this type",
        "Validate declares rules for '{0}', {1}",
        Category,
        DiagnosticSeverity.Error,
        true
    );

    public static readonly DiagnosticDescriptor ConstantRequired = new(
        "LPAD3111",
        "The argument must be a constant",
        "{0} takes a constant: the generator writes it into the validator",
        Category,
        DiagnosticSeverity.Error,
        true
    );

    public static readonly DiagnosticDescriptor RulesNotCarried = new(
        "LPAD3112",
        "The rules of a member are not carried over",
        "The rules of '{0}' in {1} are not checked for {2}: {3}. Declare them for {2}, or leave the member out.",
        Category,
        DiagnosticSeverity.Warning,
        true
    );

    public static readonly DiagnosticDescriptor PatternNotPublished = new(
        "LPAD3113",
        "The pattern can't be published",
        "The pattern '{0}' of '{1}' is left out of the OpenAPI and AsyncAPI documents: {2}",
        Category,
        DiagnosticSeverity.Warning,
        true,
        "A schema's pattern is an ECMA-262 (JavaScript) expression. The rule is checked, but no document can say so: write it with what both have, or pass a [GeneratedRegex] to Matches, which no document states."
    );

    public static DiagnosticDescriptor? Find(string id) => id switch
    {
        "LPAD1045" => Api.Core.ApiDiagnostics.ValidatedRequestWithoutCase,
        "LPAD3101" => GenericType,
        "LPAD3102" => NotAccessible,
        "LPAD3103" => RuleDoesNotApply,
        "LPAD3104" => UnsupportedDataAnnotation,
        "LPAD3105" => InvalidArgument,
        "LPAD3106" => NestedNotValidatable,
        "LPAD3107" => StatementNotAllowed,
        "LPAD3108" => CallNotUnderstood,
        "LPAD3109" => MustBePartial,
        "LPAD3110" => TargetNotSupported,
        "LPAD3111" => ConstantRequired,
        "LPAD3112" => RulesNotCarried,
        "LPAD3113" => PatternNotPublished,
        _ => null,
    };
}
