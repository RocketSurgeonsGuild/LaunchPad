using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.LaunchPad.Validation;

namespace Validation.Analyzers.Tests;

/// <summary>
///     The generator writes the text of a rule into the manifest as the compiler writes it in C#, and the OpenAPI documents read it back.
/// </summary>
public class ManifestTextTests
{
    // Every character on its own and beside a digit, which an escape of up to four digits would take with it.
    [Test]
    public async Task Should_Read_Back_Every_Character()
    {
        List<string> wrong = [];
        for (var code = 0; code <= char.MaxValue; code++)
        {
            foreach (var text in new[] { $"{(char)code}", $"{(char)code}0", $"a{(char)code}Fb", })
            {
                if (Read(SymbolDisplay.FormatLiteral(text, true)) != text) wrong.Add($"{code:X4}: {SymbolDisplay.FormatLiteral(text, true)}");
            }
        }

        await wrong.Should().BeEmpty();
    }

    [Test]
    [Arguments("""^\d{2},"(a|b)"\\$""")]
    [Arguments("each ), when (")]
    [Arguments("🚀\u2028\r\n\t")]
    [Arguments("")]
    public async Task Should_Read_Back_Text(string text)
    {
        var rule = ValidatedRule.Parse($"each Matches({SymbolDisplay.FormatLiteral(text, true)}, 3)");

        await rule.TryGetText(0, out var read).Should().BeTrue();
        await read.Should().BeEqualTo(text);
        await rule.Arguments.Count.Should().BeEqualTo(2);
        await rule.TryGetNumber(1, out var number).Should().BeTrue();
        await number.Should().BeEqualTo(3);
    }

    // What an application writes in a Validate function reaches the manifest by its value, so these are for a manifest an older version wrote.
    [Test]
    [Arguments("""
               "\x41\x9z\u0041\U0001F680\e\'"
               """, "A\tzA🚀\e'")]
    [Arguments("""
               "\x"
               """, "x")]
    public async Task Should_Read_Every_Escape_Of_The_Language(string literal, string text) => await Read(literal).Should().BeEqualTo(text);

    private static string? Read(string literal) => ValidatedRule.Parse($"Matches({literal})").TryGetText(0, out var text) ? text : null;
}
