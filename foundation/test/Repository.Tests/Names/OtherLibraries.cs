namespace Repository.Tests.Names;

/// <summary>
///     Types of other libraries the generators know by their name alone. Any other such name is one of LaunchPad's, so a type of LaunchPad's that is
///     renamed is found where its old name is still looked up.
/// </summary>
internal static class OtherLibraries
{
    /// <summary>The names, without a namespace.</summary>
    public static IReadOnlySet<string> Types { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        "AllowNullAttribute",
        "CancellationToken",
        "CompareAttribute",
        "CompilerGeneratedAttribute",
        "DataMemberAttribute",
        "DateOnly",
        "DateTimeOffset",
        "DbContext",
        "DbSet",
        "DisallowNullAttribute",
        "DovetailExportAttribute",
        "DovetailHostTypeAttribute",
        "Exception",
        "ExperimentalAttribute",
        "GeneratedRegexAttribute",
        "Guid",
        "Half",
        "IAsyncEnumerable`1",
        "ICollection",
        "ICollection`1",
        "IDictionary`2",
        "IEnumerable`1",
        "IEquatable",
        "IReadOnlyDictionary`2",
        "Int128",
        "JsonConverter",
        "JsonConverterAttribute",
        "JsonDerivedTypeAttribute",
        "JsonIgnoreAttribute",
        "JsonIncludeAttribute",
        "JsonObjectCreationHandlingAttribute",
        "JsonPolymorphicAttribute",
        "LocalDate",
        "LocalTime",
        "MaybeNullAttribute",
        "ObsoleteAttribute",
        "Optional",
        "ProtoContractAttribute",
        "ProtoMemberAttribute",
        "ProtoPartialMemberAttribute",
        "RangeAttribute",
        "Regex",
        "RegularExpressionAttribute",
        "RequiredAttribute",
        "ServerSentEventsResult",
        "SetsRequiredMembersAttribute",
        "StringLengthAttribute",
        "Task",
        "TimeOnly",
        "UInt128",
        "UnitTestJointAttribute",
        "ValidationAttribute",
        "ValueTask",
    };
}
