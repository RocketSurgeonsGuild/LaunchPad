using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Patterns;

namespace Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

/// <summary>
///     Reads the rules of a text: what each kind says is in <see cref="KindDefaults" />, and the rules beside it add to that or win over it.
/// </summary>
internal static class StringRulesReader
{
    /// <summary>The rules of the text. The project's Trim, NotEmpty and MaxLength settings come in after: <see cref="PrimitiveSettings.Apply" />.</summary>
    public static StringRules Read(DeclaredPrimitive declaration)
    {
        var (trim, lower, upper) = KindDefaults.Normalization(declaration.Kind);
        var length = StringLength.Read(declaration);
        return new(
            trim || declaration.HasRule("TrimAttribute"),
            declaration.HasRule("TrimStartAttribute"),
            declaration.HasRule("TrimEndAttribute"),
            lower || declaration.HasRule("LowerCaseAttribute"),
            upper || declaration.HasRule("UpperCaseAttribute"),
            declaration.HasRule("NormalizeWhitespaceAttribute"),
            NotEmpty(declaration),
            length.Min,
            length.Max,
            length.IsExact,
            declaration.ErrorOf("LENGTH", length.Rule),
            Patterns(declaration).ToEquatableArray(),
            Schemes(declaration).ToEquatableArray(),
            KindDefaults.Registry(declaration.Kind)
        );
    }

    private static Check? NotEmpty(DeclaredPrimitive declaration) =>
        declaration.Rule("NotEmptyAttribute") is { } rule ? declaration.ErrorOf("EMPTY", rule)
        : KindDefaults.IsNeverEmpty(declaration.Kind) ? declaration.ErrorOf("EMPTY", orOfKind: true)
        : null;

    // The kind's pattern first, then each [Regex], then each [GeneratedRegex] member of the domain primitive, which the regular expression
    // generator implements.
    private static IEnumerable<RegexRule> Patterns(DeclaredPrimitive declaration)
    {
        if (KindDefaults.Pattern(declaration.Kind) is { } name)
            yield return new($"{GeneratedRegexes.PrimitivePatterns}.{name}", null, declaration.ErrorOf("FORMAT", orOfKind: true), null, true);

        // Each is a field the generator writes: Pattern0, Pattern1, ..., skipping a name the domain primitive uses.
        var field = 0;
        foreach (var rule in declaration.Rules)
        {
            if (rule is not { AttributeClass.Name: "RegexAttribute", ConstructorArguments: [{ Value: string text }] }) continue;
            while (declaration.Type.MemberNames.Contains($"Pattern{field}")) field++;
            // Built to match what the published pattern matches.
            var pattern = PublishedPattern.Read(text);
            yield return new($"Pattern{field++}", pattern.Checked, declaration.ErrorOf("FORMAT", rule), pattern.Text);
        }

        foreach (var (expression, attribute) in GeneratedRegexes.Members(declaration.Type))
        {
            yield return new(expression, null, new("FORMAT", null), GeneratedRegexes.Read(attribute)?.Published.Text);
        }
    }

    private static string[] Schemes(DeclaredPrimitive declaration)
    {
        if (declaration.Kind != "Url") return [];
        string[] allowed = declaration.Setting("AllowedSchemes") is { Kind: TypedConstantKind.Array, IsNull: false } schemes
            ? [.. schemes.Values.Select(static z => z.Value as string).Where(static z => !string.IsNullOrWhiteSpace(z))!]
            : [];
        return allowed.Length > 0 ? allowed : ["https", "http"];
    }
}

/// <summary>How long a text may be.</summary>
/// <param name="Min">The fewest characters.</param>
/// <param name="Max">The most.</param>
/// <param name="IsExact">Whether there is one length only, which the error then names.</param>
/// <param name="Rule">The rule that gives the error its code and message.</param>
internal sealed record StringLength(int? Min, int? Max, bool IsExact, AttributeData? Rule)
{
    /// <summary>What the rules say, and what the kind does (its MinLength and MaxLength, or its defaults) where no rule sets a bound.</summary>
    public static StringLength Read(DeclaredPrimitive declaration)
    {
        var rules = OfRules(declaration);
        var (min, max) = KindDefaults.Length(declaration.Kind, declaration.Attribute);
        min = rules.Min ?? min;
        max = rules.Max ?? max;
        return new(min, max, rules.IsExact || ( KindDefaults.IsCode(declaration.Kind) && min == max ), rules.Rule);
    }

    // [ExactLength] says all there is to say. [MinLength] and [MaxLength] win over the bounds of [Length].
    private static StringLength OfRules(DeclaredPrimitive declaration)
    {
        if (declaration.Rule("ExactLengthAttribute") is { ConstructorArguments: [{ Value: int exact }] } exactRule) return new(exact, exact, true, exactRule);

        int? min = null, max = null;
        AttributeData? rule = null;
        if (declaration.Rule("LengthAttribute") is { ConstructorArguments: [{ Value: int from }, { Value: int to }] } length) (min, max, rule) = (from, to, length);
        if (declaration.Rule("MinLengthAttribute") is { ConstructorArguments: [{ Value: int fewest }] } minRule) (min, rule) = (fewest, rule ?? minRule);
        if (declaration.Rule("MaxLengthAttribute") is { ConstructorArguments: [{ Value: int most }] } maxRule) (max, rule) = (most, rule ?? maxRule);
        return new(min, max, false, rule);
    }
}
