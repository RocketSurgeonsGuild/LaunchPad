using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Rocket.Surgery.LaunchPad.Validation.Analyzers.Model;

/// <summary>A type that is validated, as the generated code names it and its validator.</summary>
internal sealed record TargetModel(
    string Namespace,
    string ValidatorName,
    string Type,
    string DocumentationName,
    string HintName,
    bool IsPublic,
    bool IsReferenceType
)
{
    /// <summary>The validator's name with its namespace, as generated code refers to it.</summary>
    public string ValidatorFullName => Namespace.Length == 0 ? "global::" + ValidatorName : "global::" + Namespace + "." + ValidatorName;
}

/// <summary>A type whose members carry rule attributes. It holds no symbols, so the generator can cache it.</summary>
internal sealed record ValidatedTypeModel(TargetModel Target, EquatableArray<MemberModel> Members);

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
/// <param name="Target">The type validated, as generated code names it.</param>
/// <param name="Validator">The validator named by <c>[ValidateWith]</c>, or <see langword="null" /> for the one of the type.</param>
/// <param name="IsAsync">Whether the validator is known to be asynchronous only, from a referenced assembly or from the one named.</param>
/// <param name="IsCollection">Whether the member is a collection validated item by item.</param>
/// <param name="CanBeNull">Whether the member can be null.</param>
/// <param name="ItemCanBeNull">Whether an item of the collection can be null.</param>
internal sealed record NestedModel(string Target, string? Validator, bool IsAsync, bool IsCollection, bool CanBeNull, bool ItemCanBeNull);

/// <summary>
///     The rules a <c>Validate</c> function or an <c>IValidator</c> class declares for a type, already written: the methods the generator adds
///     to the type that contains the function, one for each member the rules are about.
/// </summary>
/// <param name="Target">The type the rules are for.</param>
/// <param name="Container">The type that contains the function, or the class validator, as generated code names it.</param>
/// <param name="IsClass">Whether it is a class validator, whose methods are called on an instance of it.</param>
/// <param name="IsPublic">Whether the container, and so its rule methods, can be seen from other assemblies.</param>
/// <param name="HintName">The name of the file the methods are written to.</param>
/// <param name="Order">Where the declaration is, which orders the contributors of one type.</param>
/// <param name="Usings">The using directives of the file, which the copied lambdas are read with.</param>
/// <param name="Namespace">The namespace of the container.</param>
/// <param name="NamespaceUsings">The using directives inside the namespace.</param>
/// <param name="Containers">The declarations to reopen, outermost first: <c>partial class Name</c>.</param>
/// <param name="Dependencies">The function's parameters after the builder.</param>
/// <param name="Members">The rule methods.</param>
/// <param name="Fields">The fields the methods use: the regular expressions of patterns.</param>
internal sealed record ContributorModel(
    TargetModel Target,
    string Container,
    bool IsClass,
    bool IsPublic,
    string HintName,
    string Order,
    EquatableArray<string> Usings,
    string Namespace,
    EquatableArray<string> NamespaceUsings,
    EquatableArray<string> Containers,
    EquatableArray<DependencyModel> Dependencies,
    EquatableArray<ContributedMemberModel> Members,
    EquatableArray<string> Fields
);

/// <summary>What the syntax provider makes of a <c>Validate</c> method.</summary>
internal sealed record ContributorResult(ContributorModel? Model, EquatableArray<DiagnosticModel> Diagnostics);

/// <summary>A parameter of a <c>Validate</c> function after the builder: a service, or the cancellation token.</summary>
internal sealed record DependencyModel(string Type, string Name, bool IsCancellationToken, bool IsPublic);

/// <summary>A rule method written from a function or a class validator.</summary>
/// <param name="Member">The member the rules are about, or empty for the whole value.</param>
/// <param name="Type">The member's type.</param>
/// <param name="Method">The method's name.</param>
/// <param name="IsAsync">Whether a rule waits, so the method is asynchronous.</param>
/// <param name="ReadsValue">Whether the method takes the whole value as well as the member's.</param>
/// <param name="Body">The method's body, indented from its braces.</param>
/// <param name="Manifest">The rules as the manifest states them.</param>
/// <param name="Nested">How the member is validated with a validator of its own, if the rules say so.</param>
internal sealed record ContributedMemberModel(
    string Member,
    string Type,
    string Method,
    bool IsAsync,
    bool ReadsValue,
    string Body,
    EquatableArray<string> Manifest,
    NestedModel? Nested
);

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
