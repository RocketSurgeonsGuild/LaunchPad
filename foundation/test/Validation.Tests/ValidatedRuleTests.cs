using Rocket.Surgery.LaunchPad.Validation;

namespace Validation.Tests;

/// <summary>How a rule is read from the text the manifest of a validator has of it.</summary>
public class ValidatedRuleTests
{
    [Test]
    [Arguments("NotEmpty", "NotEmpty", false, false)]
    [Arguments("each NotEmpty", "NotEmpty", true, false)]
    [Arguments("when NotEmpty", "NotEmpty", false, true)]
    [Arguments("each when MaxLength(3)", "MaxLength", true, true)]
    [Arguments("when each MaxLength(3)", "MaxLength", true, true)]
    public async Task Should_Read_What_A_Rule_Is_About(string text, string name, bool each, bool conditional)
    {
        var rule = ValidatedRule.Parse(text);

        await rule.Name.Should().BeEqualTo(name);
        await rule.ForEachItem.Should().BeEqualTo(each);
        await rule.IsConditional.Should().BeEqualTo(conditional);
    }

    // A comma in brackets or in quotes doesn't end an argument, nor does a bracket in quotes begin or end anything.
    [Test]
    [Arguments("NotEmpty()", new string[0])]
    [Arguments("Length(2, 4)", new[] { "2", "4" })]
    [Arguments("Length(Math.Min(2, 3), 4)", new[] { "Math.Min(2, 3)", "4" })]
    [Arguments("Length(Sizes[1, 2], 4)", new[] { "Sizes[1, 2]", "4" })]
    [Arguments("Length(new[] { 1, 2 }.Length, 4)", new[] { "new[] { 1, 2 }.Length", "4" })]
    [Arguments("Length(F((1, 2), G[3, 4]), 5)", new[] { "F((1, 2), G[3, 4])", "5" })]
    [Arguments("""Equal("a, b", "(", 3)""", new[] { "\"a, b\"", "\"(\"", "3" })]
    [Arguments("""Equal("]", 3)""", new[] { "\"]\"", "3" })]
    [Arguments("""Equal("a\", b", 3)""", new[] { "\"a\\\", b\"", "3" })]
    [Arguments("""Equal("\\", 3)""", new[] { "\"\\\\\"", "3" })]
    public async Task Should_Read_The_Arguments(string text, string[] arguments) =>
        await ValidatedRule.Parse(text).Arguments.Should().BeEquivalentTo(arguments, CollectionOrdering.Matching);

    [Test]
    [Arguments("""Matches("^a$")""", "^a$")]
    [Arguments("""Matches("")""", "")]
    [Arguments("""Matches("\u00E9")""", "\u00E9")]
    [Arguments("""Matches("\u00e9A")""", "\u00E9A")]
    [Arguments("""Matches("\U0001F680a")""", "\U0001F680a")]
    [Arguments("""Matches("\x9")""", "\t")]
    [Arguments("""Matches("\x41-")""", "A-")]
    [Arguments("""Matches("\x00412")""", "A2")]
    [Arguments("""Matches("\0\a\b\e\f\n\r\t\v")""", "\0\a\b\e\f\n\r\t\v")]
    [Arguments("""Matches("\"\\'")""", "\"\\'")]
    [Arguments("""Matches("\\u0041")""", "\\u0041")]
    public async Task Should_Read_A_Text(string rule, string expected)
    {
        await ValidatedRule.Parse(rule).TryGetText(0, out var text).Should().BeTrue();
        await text.Should().BeEqualTo(expected);
    }

    [Test]
    [Arguments("Matches(Pattern)")]
    [Arguments("Matches()")]
    [Arguments("""Matches("a" + B)""")]
    [Arguments("""Matches(A + "b")""")]
    public async Task Should_Not_Take_An_Expression_For_A_Text(string rule) => await ValidatedRule.Parse(rule).TryGetText(0, out _).Should().BeFalse();

    [Test]
    [Arguments("30", 30)]
    [Arguments("-1.5m", -1.5)]
    [Arguments("30UL", 30)]
    [Arguments("0.25d", 0.25)]
    [Arguments("0.5F", 0.5)]
    public async Task Should_Read_A_Number(string argument, double expected)
    {
        await ValidatedRule.Parse($"LessThan({argument})").TryGetNumber(0, out var number).Should().BeTrue();
        await number.Should().BeEqualTo(expected);
        await ValidatedRule.Parse($"LessThan({argument})").TryGetNumber(1, out _).Should().BeFalse();
        await ValidatedRule.Parse($"LessThan(Max{argument})").TryGetNumber(0, out _).Should().BeFalse();
    }
}
