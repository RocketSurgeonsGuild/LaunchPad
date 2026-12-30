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
        var published = Patterns.Select(static z => PublishedPattern.Read(z)).ToArray();
        await published.Where(static z => z.Text is null).Select(static z => $"{z.Checked}: {z.Problem}").Should().BeEmpty();
        // One schema for all of them, as each is compiled.
        var schema = JsonSchema.FromText(
            JsonSerializer.Serialize(
                new Dictionary<string, object>
                {
                    ["$schema"] = "https://json-schema.org/draft/2020-12/schema",
                    ["$id"] = "https://launchpad.test/patterns",
                    ["properties"] = published.Select(static (z, i) => (z.Text, i)).ToDictionary(static z => $"p{z.i}", static z => new { pattern = z.Text }),
                }
            )
        );

        var disagreements = new List<string>();
        for (var i = 0; i < published.Length; i++)
        {
            var regex = new Regex(published[i].Checked, published[i].Options | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
            foreach (var value in Values)
            {
                var accepted = regex.IsMatch(value);
                var valid = schema.Validate(JsonSerializer.Serialize(new Dictionary<string, string> { [$"p{i}"] = value }));
                if (accepted != valid) disagreements.Add($"{Patterns[i]} on {JsonSerializer.Serialize(value)}: LaunchPad {accepted}, the schema {valid}");
            }
        }

        await disagreements.Should().BeEmpty();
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
}
