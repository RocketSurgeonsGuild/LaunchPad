using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Validation.Analyzers;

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

    public static DiagnosticDescriptor? Find(string id) => id switch
    {
        "LPAD3101" => GenericType,
        "LPAD3102" => NotAccessible,
        "LPAD3103" => RuleDoesNotApply,
        "LPAD3104" => UnsupportedDataAnnotation,
        "LPAD3105" => InvalidArgument,
        "LPAD3106" => NestedNotValidatable,
        _ => null,
    };
}
