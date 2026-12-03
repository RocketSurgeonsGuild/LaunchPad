using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Rocket.Surgery.LaunchPad.Validation.Analyzers.Model;

/// <summary>A type that has rules, and everything the generator writes its validator from. It holds no symbols, so the generator can cache it.</summary>
internal sealed record ValidatedTypeModel(
    string Namespace,
    string ValidatorName,
    string Type,
    string DocumentationName,
    string HintName,
    bool IsPublic,
    bool IsReferenceType,
    EquatableArray<MemberModel> Members
)
{
    /// <summary>The validator's name with its namespace, as generated code refers to it.</summary>
    public string ValidatorFullName => Namespace.Length == 0 ? "global::" + ValidatorName : "global::" + Namespace + "." + ValidatorName;
}

/// <summary>What the syntax provider makes of a type declaration: the model, if the type has rules the generator can write, and what it reports.</summary>
internal sealed record ValidatedTypeResult(ValidatedTypeModel? Model, EquatableArray<DiagnosticModel> Diagnostics);

/// <summary>A member with rules, or one validated with a validator of its own.</summary>
internal sealed record MemberModel(
    string Name,
    string Type,
    bool ReadsValue,
    EquatableArray<ReadModel> Reads,
    EquatableArray<RuleModel> Rules,
    EquatableArray<RegexModel> Regexes,
    NestedModel? Nested
);

/// <summary>Another member a rule reads: the one a comparison is made with.</summary>
internal sealed record ReadModel(string Name, string Parameter, string Type);

/// <summary>One rule of a member, ready to write.</summary>
/// <param name="Check">The expression that is <see langword="true" /> when the value meets the rule.</param>
/// <param name="Code">The code of its failures.</param>
/// <param name="Message">The message template of its failures.</param>
/// <param name="Severity">The <c>ValidationSeverity</c> member's name.</param>
/// <param name="Arguments">The message's placeholders after <c>{Name}</c> and <c>{Value}</c>.</param>
/// <param name="Manifest">The rule as the manifest states it: <c>MaxLength(30)</c>.</param>
internal sealed record RuleModel(string Check, string Code, string Message, string Severity, EquatableArray<ArgumentModel> Arguments, string Manifest);

/// <summary>A placeholder of a rule's message and the expression of its value.</summary>
internal sealed record ArgumentModel(string Name, string Expression);

/// <summary>A regular expression a rule matches against, held in a field of the validator.</summary>
internal sealed record RegexModel(string Field, string Pattern, string Options);

/// <summary>How a member is validated with a validator of its own.</summary>
/// <param name="Service">The type the validator is asked of the service provider as.</param>
/// <param name="IsCollection">Whether the member is a collection validated item by item.</param>
/// <param name="CanBeNull">Whether the member can be null.</param>
/// <param name="ItemCanBeNull">Whether an item of the collection can be null.</param>
internal sealed record NestedModel(string Service, bool IsCollection, bool CanBeNull, bool ItemCanBeNull);

/// <summary>A diagnostic without its symbols: the descriptor's id, where it is, and its arguments.</summary>
internal sealed record DiagnosticModel(string Id, string? Path, TextSpan Span, LinePositionSpan LineSpan, EquatableArray<string> Arguments)
{
    public static DiagnosticModel Create(DiagnosticDescriptor descriptor, Location? location, params string[] arguments) => new(
        descriptor.Id,
        location?.SourceTree?.FilePath,
        location?.SourceSpan ?? default,
        location?.GetLineSpan().Span ?? default,
        arguments.ToEquatableArray()
    );

    public Diagnostic? ToDiagnostic() => Diagnostics.Find(Id) is { } descriptor
        ? Diagnostic.Create(descriptor, Path is null ? Location.None : Location.Create(Path, Span, LineSpan), [.. Arguments.Items])
        : null;
}
