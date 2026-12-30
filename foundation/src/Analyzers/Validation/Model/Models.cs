using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Rocket.Surgery.LaunchPad.Analyzers.Validation.Model;

/// <summary>A type that is validated, as the generated code names it and its validator.</summary>
/// <param name="Namespace">The namespace the validator is written in: the type's.</param>
/// <param name="ValidatorName">The validator's name.</param>
/// <param name="Type">The type, as generated code names it. It is also what the generator knows the type by.</param>
/// <param name="DocumentationName">The type, as a documentation comment refers to it.</param>
/// <param name="HintName">The name of the file the validator is written to.</param>
/// <param name="IsPublic">Whether the type can be seen from other assemblies.</param>
/// <param name="IsReferenceType">Whether a value of the type can be null.</param>
/// <param name="IsForeign">Whether another assembly declares the type: this one only adds rules to it.</param>
internal sealed record TargetModel(
    string Namespace,
    string ValidatorName,
    string Type,
    string DocumentationName,
    string HintName,
    bool IsPublic,
    bool IsReferenceType,
    bool IsForeign
)
{
    /// <summary>The validator's name with its namespace, as generated code refers to it.</summary>
    public string ValidatorFullName => Namespace.Length == 0 ? "global::" + ValidatorName : "global::" + Namespace + "." + ValidatorName;
}

/// <summary>A type whose members carry rule attributes. It holds no symbol and no position, and compares by its value.</summary>
internal sealed record ValidatedTypeModel(TargetModel Target, EquatableArray<MemberModel> Members, LinkModel? Links);

/// <summary>What the syntax provider makes of a type declaration: the model, if the type has rules the generator can write, and what it reports.</summary>
/// <param name="Model">The model, which holds no position: files are written from it.</param>
/// <param name="Diagnostics">What is wrong with the type's rules.</param>
/// <param name="InheritLocations">Where each <c>[InheritFrom]</c> of the model's links is, in their order.</param>
internal sealed record ValidatedTypeResult(ValidatedTypeModel? Model, EquatableArray<DiagnosticModel> Diagnostics, EquatableArray<LocationModel> InheritLocations);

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
/// <param name="IsPublic">Whether the validator can be named in the signature of a public constructor.</param>
/// <param name="Reaches">The types whose validators the validator is made with, and theirs in turn, as far as referenced assemblies say.</param>
/// <param name="IsCollection">Whether the member is a collection validated item by item.</param>
/// <param name="CanBeNull">Whether the member can be null.</param>
/// <param name="ItemCanBeNull">Whether an item of the collection can be null.</param>
internal sealed record NestedModel(string Target, string? Validator, bool IsPublic, EquatableArray<string> Reaches, bool IsCollection, bool CanBeNull, bool ItemCanBeNull);

/// <summary>
///     The rules a <c>Validate</c> function or an <c>IValidatorDefinition</c> class declares for a type, already written: the methods the generator adds
///     to the type that contains the function, one for each member the rules are about.
/// </summary>
/// <param name="Target">The type the rules are for.</param>
/// <param name="Container">The type that contains the function, or the class validator, as generated code names it.</param>
/// <param name="IsClass">Whether it is a class validator, whose methods are called on an instance of it.</param>
/// <param name="IsPublic">Whether the container, and so its rule methods, can be seen from other assemblies.</param>
/// <param name="HintName">The name of the file the methods are written to.</param>
/// <param name="Usings">The using directives of the file, which the copied lambdas are read with.</param>
/// <param name="Namespace">The namespace of the container.</param>
/// <param name="NamespaceUsings">The using directives inside the namespace.</param>
/// <param name="Containers">The declarations to reopen, outermost first: <c>partial class Name</c>.</param>
/// <param name="Dependencies">The function's parameters after the builder.</param>
/// <param name="Members">The rule methods.</param>
/// <param name="Fields">The fields the methods use: the regular expressions of patterns.</param>
/// <param name="Links">For a type of another assembly: where else its rules come from.</param>
/// <param name="Includes">The types whose rules <c>Include</c> applies.</param>
internal sealed record ContributorModel(
    TargetModel Target,
    string Container,
    bool IsClass,
    bool IsPublic,
    string HintName,
    EquatableArray<string> Usings,
    string Namespace,
    EquatableArray<string> NamespaceUsings,
    EquatableArray<string> Containers,
    EquatableArray<DependencyModel> Dependencies,
    EquatableArray<ContributedMemberModel> Members,
    EquatableArray<string> Fields,
    LinkModel? Links,
    EquatableArray<InheritLinkModel> Includes
);

/// <summary>What the syntax provider makes of a <c>Validate</c> method.</summary>
/// <param name="Model">The model, which holds no position: files are written from it.</param>
/// <param name="Diagnostics">What is wrong with the method.</param>
/// <param name="Order">Where the method is, as text that sorts: the rules of a type's functions run in the order they are written in.</param>
/// <param name="IncludeLocations">Where each <c>Include</c> of the model is, in their order.</param>
internal sealed record ContributorResult(ContributorModel? Model, EquatableArray<DiagnosticModel> Diagnostics, string Order, EquatableArray<LocationModel> IncludeLocations);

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
/// <param name="Finds">The statements that find the collections in an item of the member that have rules for each of their items.</param>
internal sealed record ContributedMemberModel(
    string Member,
    string Type,
    string Method,
    bool IsAsync,
    bool ReadsValue,
    string Body,
    EquatableArray<string> Manifest,
    NestedModel? Nested,
    string Finds
);

/// <summary>Where something is declared, without its syntax tree: what a diagnostic reported after the models are merged points at.</summary>
internal sealed record LocationModel(string? Path, TextSpan Span, LinePositionSpan LineSpan)
{
    public static LocationModel None { get; } = new(null, default, default);

    public static LocationModel Create(Location? location) =>
        location?.SourceTree is null ? None : new(location.SourceTree.FilePath, location.SourceSpan, location.GetLineSpan().Span);

    public Location ToLocation() => Path is null ? Location.None : Location.Create(Path, Span, LineSpan);
}

/// <summary>
///     Where else the rules of a type come from: the types it is (its base classes and interfaces), the types whose members
///     <c>[InheritFrom]</c> copies onto it, and the type a <c>[Mutable]</c> view model is of. Which of them have rules is decided when the
///     models are merged: a function in another file may declare some.
/// </summary>
/// <param name="IsA">The base classes, the farthest first, then the interfaces. For a type of another assembly, the type itself first.</param>
/// <param name="Inherits">One for each <c>[InheritFrom]</c>.</param>
/// <param name="Mutable">The type the view model is of.</param>
/// <param name="Declared">The members the type declares itself, which a carried rule may compare with.</param>
internal sealed record LinkModel(
    EquatableArray<SourceLinkModel> IsA,
    EquatableArray<InheritLinkModel> Inherits,
    MutableLinkModel? Mutable,
    EquatableArray<CopiedMemberModel> Declared
)
{
    public bool IsEmpty => IsA.Length == 0 && Inherits.Length == 0 && Mutable is null;
}

/// <summary>A type whose rules apply, and the validators referenced assemblies wrote for it.</summary>
/// <param name="Type">The type, as generated code names it.</param>
/// <param name="Referenced">Its validators in referenced assemblies: the one of the assembly that declares it, then those of the others.</param>
internal sealed record SourceLinkModel(string Type, EquatableArray<SourceModel> Referenced);

/// <summary>The members one <c>[InheritFrom]</c>, or one <c>Include</c>, takes the rules of.</summary>
/// <param name="Source">The type the members come from.</param>
/// <param name="Name">That type, as a message names it.</param>
/// <param name="Members">The members the type has from it.</param>
internal sealed record InheritLinkModel(SourceLinkModel Source, string Name, EquatableArray<CopiedMemberModel> Members);

/// <summary>A member a type has from another: its name, and its type as generated code names it.</summary>
internal sealed record CopiedMemberModel(string Name, string Type);

/// <summary>The type a <c>[Mutable]</c> view model is of.</summary>
/// <param name="Type">The type, as generated code names it.</param>
/// <param name="IsValidated">Whether a referenced assembly has a validator for it.</param>
/// <param name="IsPublic">Whether the type can be named in the signature of a public constructor.</param>
/// <param name="Reaches">The types whose validators the type's validator is made with, and theirs in turn, as far as referenced assemblies say.</param>
/// <param name="Sources">The type, then its base classes and interfaces: where the rules of its members are.</param>
/// <param name="Members">The properties the view model has.</param>
internal sealed record MutableLinkModel(
    string Type,
    bool IsValidated,
    bool IsPublic,
    EquatableArray<string> Reaches,
    EquatableArray<SourceLinkModel> Sources,
    EquatableArray<CopiedMemberModel> Members
);

/// <summary>A validator of a referenced assembly, as its manifest describes it.</summary>
/// <param name="Target">The type it validates.</param>
/// <param name="Validator">The validator, as generated code names it.</param>
/// <param name="IsStatic">Whether its rule methods are static: it then takes no services.</param>
/// <param name="IsPublic">Whether it can be named in the signature of a public member.</param>
/// <param name="HasDeclared">Whether it has rules at all.</param>
/// <param name="DeclaredAsync">Whether a rule it declares waits.</param>
/// <param name="Reaches">The types whose validators it is made with, and theirs in turn.</param>
/// <param name="Members">Its rule methods.</param>
internal sealed record SourceModel(
    string Target,
    string Validator,
    bool IsStatic,
    bool IsPublic,
    bool HasDeclared,
    bool DeclaredAsync,
    EquatableArray<string> Reaches,
    EquatableArray<SourceMemberModel> Members
);

/// <summary>A rule method of a validator of a referenced assembly.</summary>
/// <param name="Member">The member whose rules it checks, or empty for the whole value.</param>
/// <param name="Method">The method's name.</param>
/// <param name="Type">The type of the member's value, as generated code names it.</param>
/// <param name="IsStatic">Whether it is static: it then needs nothing the validator was made with.</param>
/// <param name="IsAsync">Whether it waits.</param>
/// <param name="ReadsValue">Whether it takes the whole value.</param>
/// <param name="Reads">The other members it takes the values of.</param>
/// <param name="Rules">The rules, as the manifest states them.</param>
internal sealed record SourceMemberModel(
    string Member,
    string Method,
    string Type,
    bool IsStatic,
    bool IsAsync,
    bool ReadsValue,
    EquatableArray<string> Reads,
    EquatableArray<string> Rules
);

/// <summary>
///     A rule the validator of a type can't take from another type (LPAD3112), found once the models are together. They hold no position, so it
///     says which <c>[InheritFrom]</c> or <c>Include</c> it is about and the report looks up where that is.
/// </summary>
/// <param name="Owner">The type with the <c>[InheritFrom]</c>, or the hint name of the function or class with the <c>Include</c>.</param>
/// <param name="Index">Which of the owner's it is.</param>
/// <param name="Arguments">The arguments of the message.</param>
internal sealed record UncarriedRule(string Owner, int Index, EquatableArray<string> Arguments);

/// <summary>What the models of a compilation come to: the files, and the rules that can't be carried.</summary>
internal sealed record ValidatorFiles(EquatableArray<GeneratedFile> Files, EquatableArray<UncarriedRule> Uncarried)
{
    public static ValidatorFiles None { get; } = new(EquatableArray<GeneratedFile>.Empty, EquatableArray<UncarriedRule>.Empty);
}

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
