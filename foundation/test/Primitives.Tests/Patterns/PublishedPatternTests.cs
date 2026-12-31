using System.Text.Json;
using System.Text.RegularExpressions;

using Corvus.Text.Json.Validator;

using Rocket.Surgery.LaunchPad.Patterns;
using Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

namespace Primitives.Tests.Patterns;

/// <summary>
///     What a schema states of a .NET pattern, and the .NET pattern that matches the same values: LaunchPad's two analyzer assemblies compile
///     the same files, so this covers the rules of validators too.
/// </summary>
public class PublishedPatternTests
{
    // Values that tell .NET from ECMA-262: digits, letters and white space outside ASCII, a line end after the value, a character that is two
    // UTF-16 code units, and case.
    private static readonly string[] Values =
    [
        "", "1", "12", "1234", "\u0661", "\u0661\u0662", "a", "abc", "abc\n", "abc\r", "abc\r\n", "a\nb", "a\rb", "a\u2028b", "\n", "\r", " ", "\u00A0", "\uFEFF", "\u0085", "\u2003",
        "ABC", "Abc", "aBC", "\u00E9", "\u00C9", "caf\u00E9", "\u03B1\u03B2", "\u0391", "\u212A", "\u0130", "\u0131", "\uD83D\uDE00", "\uD83D\uDE00\uD83D\uDE00", "a\uD83D\uDE00", "_", "a_1", "-", "a-b", "a b", "a.b",
        "a@b", "AB-1234", "AB-1234\n", "aa", "abab", "{,2}", "x{,2}", "]", "[", "\\", "/", "a/b", "$", "^", "\t", "\u001B", "\u200D", "12:30", "2024-01-31",
    ];

    // The table of the issue, and what applications commonly write.
    private static readonly string[] Patterns =
    [
        @"^\d+$", "^[a-z]+$", @"^\D+$", @"^\w+$", @"^\W+$", @"^\s+$", @"^\S+$", @"\bb\b", @"\Bb", "^.$", "^.+$", "^..$", "^[^a]$", "^[^a-z]+$", @"^[\w-]+$", @"^[\w-.]+$", @"^[\d\s]+$", @"^[^\d]+$",
        @"^\p{L}+$", @"^\p{Lu}", @"^\P{L}+$", @"^[\p{L}\d_-]+$", @"^[A-Z]{2}-\d{4}$", @"\A[a-z]+\z", "abc$", "^abc", "a|b", "^(?:a|b)$", "^(a|ab)(c|bcd)?$", @"^(\w)\1$", @"^(?<first>\w\w)\k<first>$",
        "^a{2}$", "^x{,2}$", @"^\{,2\}$", "^a+?b?$", "^(?=a)[a-z]+$", "^(?!abc)[a-z]+$", "(?<=a)b", "(?<!a)b", @"^[^@\s]+@[^@\s]+$", @"^\w+\@\w$", @"^\d{2}:\d{2}$", @"^\d{4}-\d{2}-\d{2}$", @"^[a-z/]+$", "^a/b$",
        @"^\x41", @"^\u00e9$", @"^\t$", @"^\e$", @"^[\]\[]$", @"^[]]$", @"^\\$", @"^\$$", "^[$^]$", "^$", "", "^\uD83D\uDE00$", @"^[^\n]*$", @"^\cI$", "^(?:[a-z]+(?:-[a-z]+)*)?$", @"^.*\S.*$",
    ];

    // The answers of the published pattern, which Corvus gives as any JSON Schema validator does, and of the pattern LaunchPad checks.
    [Test]
    public async Task Should_Match_What_The_Published_Pattern_Matches()
    {
        var published = Patterns.Select(static z => (Pattern: z, Published: PublishedPattern.Read(z))).ToArray();
        await published.Where(static z => z.Published.Text is null).Select(static z => $"{z.Pattern}: {z.Published.Problem}").Should().BeEmpty();

        await Disagreements(published, Values).Should().BeEmpty();
    }

    // The parts of a pattern with a group and a reference to it, and what is around both.
    private static readonly string[] Groups = ["(a)", "(a|b)", "(a*)", "(a?)", "(a*?)", "(a)?", "(a)*", "(a|b)+", "(a*)*", "(a*)+", "(?:(a)|b)", "(?:b|(a))", "(?:(a)|b)*", "(?:(a*)b)+", "(?:(a)b?)*", "(?=(a))", "(?!(a))", "(?<=(a))", "(|a)", "((a)|b)"];
    private static readonly string[] References = [@"\1", @"\1?", @"\1*", @"(?:b\1)", @"(?:b\1)+", @"(?:b\1)*", @"(?:\1|b)", @"(?:b|\1)", @"(?:\1b)?", @"(?=\1)a", @"(?!\1)b", @"b(?<=\1b)", @"b(?<!\1b)", @"(\1b)", @"\1{2}"];
    private static readonly string[] Around = ["^{0}{1}$", "^(?:{0}{1})+$", "^(?:{0}{1})*b$", "^(?:{0}|{1})$", "^(?:{0}|{1})+$", "^{1}{0}$", "^(?:{1}|{0})+$", "^(?:{1}{0})+$", "(?<={0}{1})b", "^(?:{0}b|b){1}$"];

    /// <summary>Every group with every reference to it, in every place.</summary>
    private static IEnumerable<string> WithReferences() =>
        from around in Around
        from open in Groups
        from reference in References
        select string.Format(System.Globalization.CultureInfo.InvariantCulture, around, open, reference);

    // Whether a reference to a group that captured nothing matches, and what a repetition forgets, is where .NET and ECMA-262 differ most. A
    // pattern is either published, and then both give the same answers, or left out for the reason LPAD2025 and LPAD3113 report.
    [Test]
    public async Task Should_Match_The_Same_With_A_Reference_To_A_Group_Or_Leave_The_Pattern_Out()
    {
        var read = WithReferences().Append(@"^(a\1)$").Append(@"^(a\1?)+$").Select(static z => (Pattern: z, Published: PublishedPattern.Read(z))).ToArray();
        var published = read.Where(static z => z.Published.Text is { }).ToArray();

        await Disagreements(published, Texts(5)).Should().BeEmpty();
        await read.Except(published).Where(static z => z.Published.Problem?.Contains("' refers to a group that ", StringComparison.Ordinal) != true)
                  .Select(static z => $"{z.Pattern}: {z.Published.Problem}")
                  .Should()
                  .BeEmpty();
        // Enough of them are published to say so.
        await published.Length.Should().BeGreaterThan(500);
    }

    // Every text of a and b.
    private static string[] Texts(int length) =>
        [.. Enumerable.Range(0, length + 1).SelectMany(static l => Enumerable.Range(0, 1 << l).Select(n => string.Concat(Enumerable.Range(0, l).Select(i => ( n >> i & 1 ) == 0 ? 'a' : 'b'))))];

    private static List<string> Disagreements(IReadOnlyList<(string Pattern, PublishedPattern Published)> patterns, string[] values)
    {
        // One schema for all of them, as each is compiled.
        var schema = JsonSchema.FromText(
            JsonSerializer.Serialize(
                new Dictionary<string, object>
                {
                    ["$schema"] = "https://json-schema.org/draft/2020-12/schema",
                    ["$id"] = $"https://launchpad.test/patterns/{Guid.NewGuid()}",
                    ["properties"] = patterns.Select(static (z, i) => (z.Published.Text, i)).ToDictionary(static z => $"p{z.i}", static z => new { pattern = z.Text }),
                }
            )
        );

        var disagreements = new List<string>();
        for (var i = 0; i < patterns.Count; i++)
        {
            var (pattern, published) = patterns[i];
            // The values are short, so only a busy machine makes a match take long.
            var regex = new Regex(published.Checked, published.Options | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(30));
            foreach (var value in values)
            {
                var accepted = regex.IsMatch(value);
                var valid = schema.Validate(JsonSerializer.Serialize(new Dictionary<string, string> { [$"p{i}"] = value }));
                if (accepted != valid) disagreements.Add($"{pattern} on {JsonSerializer.Serialize(value)}: LaunchPad {accepted}, the schema {valid}");
            }
        }

        return disagreements;
    }

    // An expression that means the same in both is published and built as it was written, but for the $ that .NET matches before a last line feed.
    [Test]
    [Arguments("^[A-Z]{3}", "^[A-Z]{3}", "^[A-Z]{3}")]
    [Arguments("^[A-Z]{3}$", "^[A-Z]{3}$", @"^[A-Z]{3}\z")]
    [Arguments(@"\A[A-Z]{3}\z", "^[A-Z]{3}$", @"\A[A-Z]{3}\z")]
    [Arguments(@"^\d{4}$", @"^\d{4}$", @"^[0-9]{4}\z")]
    [Arguments(@"^\p{L}+$", @"^\p{L}+$", @"^\p{L}+\z")]
    [Arguments("^(?:a|b)+?$", "^(?:a|b)+?$", @"^(?:a|b)+?\z")]
    // What .NET takes and the "u" flag doesn't is written as both take it.
    [Arguments(@"\@", "@", @"\@")]
    [Arguments(@"[\w-.]", @"[\w\-.]", @"[a-zA-Z0-9_\x2D.]")]
    [Arguments("x{,2}", @"x\{,2\}", "x{,2}")]
    [Arguments(@"\e", @"\x1B", @"\e")]
    public async Task Should_Publish_And_Check_One_Meaning(string pattern, string text, string @checked)
    {
        var published = PublishedPattern.Read(pattern);

        await published.Problem.Should().BeNull();
        await published.Text.Should().BeEqualTo(text);
        await published.Checked.Should().BeEqualTo(@checked);
    }

    [Test]
    [Arguments("(?i)^abc$", RegexOptions.None, "options in a pattern ('(?i)')")]
    [Arguments("^(?i:abc)$", RegexOptions.None, "options in a pattern")]
    [Arguments(@"^\p{IsGreek}+$", RegexOptions.None, @"Unicode blocks ('\p{IsGreek}')")]
    [Arguments("^(?>a+)b$", RegexOptions.None, "atomic groups")]
    [Arguments("^(a)?(?(1)b|c)$", RegexOptions.None, "conditional groups")]
    [Arguments("^(?<open>a)(?<-open>b)$", RegexOptions.None, "balancing groups")]
    [Arguments("^[a-z-[aeiou]]+$", RegexOptions.None, "subtraction from a class")]
    [Arguments(@"^[a-z]+\Z", RegexOptions.None, @"'\Z'")]
    [Arguments(@"\Ga", RegexOptions.None, @"'\G'")]
    [Arguments("^[a-z]+$", RegexOptions.IgnoreCase, "IgnoreCase changes")]
    [Arguments("^a", RegexOptions.Multiline, "Multiline changes")]
    [Arguments("^a.b", RegexOptions.Singleline, "Singleline changes")]
    public async Task Should_Not_Publish_What_ECMA_262_Cant_Express(string pattern, RegexOptions options, string problem)
    {
        var published = PublishedPattern.Read(pattern, options);

        await published.Text.Should().BeNull();
        await published.Problem!.Should().Contain(problem);
        // The value is checked as the application wrote it.
        await published.Checked.Should().BeEqualTo(pattern);
        await published.Options.Should().BeEqualTo(options);
    }

    // An option that changes nothing the pattern says.
    [Test]
    [Arguments("^[0-9]+-[0-9]+$", RegexOptions.IgnoreCase)]
    [Arguments("[A-Z]", RegexOptions.Multiline)]
    [Arguments("^[A-Z]", RegexOptions.Singleline)]
    [Arguments("^[A-Z]$", RegexOptions.CultureInvariant | RegexOptions.Compiled)]
    public async Task Should_Publish_A_Pattern_Its_Options_Dont_Change(string pattern, RegexOptions options) =>
        await PublishedPattern.Read(pattern, options).Text.Should().BeEqualTo(pattern);

    [Test]
    public async Task Should_Leave_An_Invalid_Expression_To_The_Diagnostic_That_Reports_It()
    {
        var published = PublishedPattern.Read("[a-z");

        await published.Text.Should().BeNull();
        await published.Problem.Should().BeNull();
    }

    // A value a [GeneratedRegex], which is built as it is written, and its published pattern answer differently.
    [Test]
    [Arguments(@"^\d+\z", true)]
    [Arguments("^[A-Z]+$", true)]
    [Arguments(@"^\w+\z", true)]
    [Arguments(@"^\D\z", false)]
    [Arguments(@"^.\z", null)]
    public async Task Should_Find_A_Value_The_Two_Disagree_On(string pattern, bool? isAccepted)
    {
        var published = PublishedPattern.Read(pattern);
        var found = PatternDisagreement.Find(pattern, RegexOptions.None, published, static _ => true);

        await Assert.That(found).IsNotNull();
        await Assert.That(found!.Value.Value).IsNotNull();
        var value = found.Value.Value!;
        await Regex.IsMatch(value, pattern).Should().BeEqualTo(found.Value.IsAccepted);
        await Regex.IsMatch(value, published.Checked).Should().BeEqualTo(!found.Value.IsAccepted);
        if (isAccepted is { } accepted) await found.Value.IsAccepted.Should().BeEqualTo(accepted);
    }

    /// <summary>
    ///     An expression whose matches take too long says nothing: that no value matched in time is no disagreement, or a busy machine would report
    ///     one for a pattern that is fine.
    /// </summary>
    [Test]
    public async Task Should_Not_Report_A_Disagreement_When_Matching_Takes_Too_Long()
    {
        // The lookahead tries every way to split the letters before it gives up.
        const string pattern = @"^(?=(a+)+!)a{40}\d\z";
        await Assert.That(() => Regex.IsMatch(new string('a', 40) + "1", pattern, RegexOptions.None, TimeSpan.FromMilliseconds(250)))
           .Throws<RegexMatchTimeoutException>();

        var found = PatternDisagreement.Find(pattern, RegexOptions.None, PublishedPattern.Read(pattern), static _ => true);

        await Assert.That(found).IsNull();
    }

    /// <summary>A value whose match takes too long is left out, and the ones after it are still compared.</summary>
    [Test]
    public async Task Should_Find_A_Disagreement_After_A_Match_That_Takes_Too_Long()
    {
        const string pattern = @"^(?:(?=(a+)+!)a{40}|x)\d\z";
        var slow = new string('a', 40) + "1";

        var found = PatternDisagreement.Find(pattern, RegexOptions.None, PublishedPattern.Read(pattern), value => value == slow || value[0] == 'x');

        await Assert.That(found).IsEqualTo(new PatternDisagreement.Result("x\u0661", true));
    }

    /// <summary>A normalization can take too long as well, and an exception would end the analyzer.</summary>
    [Test]
    public async Task Should_Not_Fail_When_A_Normalization_Takes_Too_Long()
    {
        const string pattern = @"^\d+\z";

        var found = PatternDisagreement.Find(pattern, RegexOptions.None, PublishedPattern.Read(pattern), static _ => throw new RegexMatchTimeoutException());

        await Assert.That(found).IsNull();
    }
}
