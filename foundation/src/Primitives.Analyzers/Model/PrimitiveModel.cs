namespace Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

/// <summary>
///     Everything the generator needs to complete one domain primitive, read from its declaration, its attributes and the project's settings.
///     Equatable, so the generator only writes a domain primitive again when something it depends on changes.
/// </summary>
internal sealed record PrimitiveModel(
    string? Namespace,
    EquatableArray<string> ContainingTypes,
    string Name,
    string HintName,
    bool IsStruct,
    PrimitiveShape Shape,
    string Kind,
    ValueTypeInfo? Value,
    Check? KindError,
    StringRules? Strings,
    RangeRule? Range,
    DateRules? Dates,
    int? Scale,
    int Operations,
    bool RejectEmpty,
    int GuidVersion,
    EquatableArray<string> Normalizers,
    EquatableArray<string> Validators,
    EquatableArray<MemberInfo> Members,
    EquatableArray<SmartEnumMember> EnumMembers,
    EquatableArray<SmartEnumData> EnumData,
    string? Currency,
    string? ExceptionType,
    string? Format
)
{
    /// <summary>
    ///     The type as written inside its own declaration: its name, with the <c>@</c> a keyword needs.
    /// </summary>
    public string Identifier => Identifiers.EscapeType(Name);
}

internal enum PrimitiveShape
{
    String,
    Numeric,
    Date,
    StrongId,
    SmartEnum,
    ValueObject,
}

/// <summary>
///     The code and message of an error, after the attributes' overrides.
/// </summary>
internal sealed record Check(string Code, string? Message);

/// <summary>
///     A pattern the value must match.
/// </summary>
/// <param name="Expression">
///     The C# expression of its <c>Regex</c>: a <c>[GeneratedRegex]</c> property of the kind in <c>PrimitivePatterns</c>, a <c>[GeneratedRegex]</c>
///     member of the domain primitive, or for a <c>[Regex]</c> the field the generator writes.
/// </param>
/// <param name="Pattern">The pattern of a <c>[Regex]</c>, as the .NET expression that matches what the published one matches, which the generator builds into its field; null for a <c>[GeneratedRegex]</c>.</param>
/// <param name="Error">The error a value that doesn't match reports.</param>
/// <param name="Described">
///     What describes it in <c>Description.Patterns</c>, as an ECMA-262 expression; null when it can't be written as one, and for the pattern of
///     a kind.
/// </param>
/// <param name="IsKind">Whether it is the pattern of a kind, which its <c>Regex</c> describes.</param>
internal sealed record RegexRule(string Expression, string? Pattern, Check Error, string? Described, bool IsKind = false);

internal sealed record StringRules(
    bool Trim,
    bool TrimStart,
    bool TrimEnd,
    bool LowerCase,
    bool UpperCase,
    bool NormalizeWhitespace,
    Check? NotEmpty,
    int? MinLength,
    int? MaxLength,
    bool ExactLength,
    Check LengthError,
    EquatableArray<RegexRule> Regexes,
    EquatableArray<string> AllowedSchemes,
    string? Registry
);

/// <summary>
///     The bounds of a number, date or time. Min and Max are C# expressions of the value's type; MinText and MaxText describe them.
/// </summary>
internal sealed record RangeRule(
    string? Min,
    string? Max,
    string? MinText,
    string? MaxText,
    bool MinExclusive,
    bool MaxExclusive,
    Check Error
);

internal sealed record DateRules(bool PastOnly, bool FutureOnly, int? MaxAge, bool WeekdaysOnly, Check Error);

/// <summary>
///     A value a value object holds.
/// </summary>
/// <param name="Name">The property.</param>
/// <param name="Type">Its type as written in generated code.</param>
/// <param name="Value">Its type, when System.Text.Json has a converter for it or it is a NodaTime type.</param>
/// <param name="PrimitiveValue">The value of a domain primitive it holds, which it is written as in JSON.</param>
/// <param name="IsNullable">Whether it may be null.</param>
/// <param name="TypeOf">Its type as written in typeof (no nullable reference annotation).</param>
/// <param name="Underlying">Its type without any nullable annotation (the T of a Nullable&lt;T&gt;).</param>
/// <param name="IsNullableValueType">Whether it is a Nullable&lt;T&gt;.</param>
/// <param name="IsValueType">Whether its type is a struct.</param>
/// <param name="IsSmartEnum">
///     Whether it is a smart enum, which is written as its member's name in camel case and read by name (in any case) or value, like the
///     smart enum's own converter writes and reads it.
/// </param>
internal sealed record MemberInfo(
    string Name,
    string Type,
    ValueTypeInfo? Value,
    ValueTypeInfo? PrimitiveValue,
    bool IsNullable,
    string TypeOf,
    string Underlying,
    bool IsNullableValueType,
    bool IsValueType = false,
    bool IsSmartEnum = false
)
{
    /// <summary>The name as C# code writes it.</summary>
    public string Identifier => Identifiers.Escape(Name);

    public string Parameter => Identifiers.Escape(Identifiers.CamelCase(Name));
}

/// <summary>
///     A member of a smart enum: its <c>public static readonly</c> field (or get-only static property), and the class it creates, nested in the
///     smart enum, which the generator writes.
/// </summary>
/// <param name="Name">The field, which is the member's name.</param>
/// <param name="Class">The class its <c>new</c> names.</param>
internal sealed record SmartEnumMember(string Name, string Class);

/// <summary>
///     A value every member of a smart enum carries besides its own: a get-only property or readonly field the smart enum declares without an
///     initializer, which the constructor takes after the member's value.
/// </summary>
/// <param name="Name">The property or field.</param>
/// <param name="Type">Its type as written in generated code.</param>
internal sealed record SmartEnumData(string Name, string Type)
{
    /// <summary>The name of its constructor parameter: the name in camel case, without the underscores a private field starts with.</summary>
    public string Parameter => Name.TrimStart('_') is { Length: > 0 } trimmed
        ? Identifiers.Escape(Identifiers.CamelCase(trimmed))
        : "data";
}
