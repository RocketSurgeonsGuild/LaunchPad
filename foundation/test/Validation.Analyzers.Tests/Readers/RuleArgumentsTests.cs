namespace Validation.Analyzers.Tests.Readers;

/// <summary>What is given to the method that checks a rule.</summary>
public class RuleArgumentsTests : FunctionReaderTest
{
    // What is computed from the value is called with it, and the manifest has it as it was written; a constant it has by its value.
    [Test]
    [Arguments(".GreaterThan(1)", "GreaterThan(__value, 1)", "GreaterThan(1)", false)]
    [Arguments(".InclusiveBetween(1, 2 + 3)", "InclusiveBetween(__value, 1, 2 + 3)", "InclusiveBetween(1, 5)", false)]
    [Arguments(".GreaterThan(x => x.Name.Length)", "GreaterThan(__value, __rule0(__instance))", "GreaterThan(x => x.Name.Length)", true)]
    public async Task Should_Copy_Or_Call_An_Argument(string calls, string check, string manifest, bool readsValue)
    {
        var (chain, into, context) = Chain("Budget", calls);

        await context.Diagnostics.Should().BeEmpty();
        await chain.Rules.Single().Check.Should().EndWith(".Rule." + check);
        await chain.Rules.Single().Manifest.Should().BeEqualTo(manifest);
        await into.ReadsValue.Should().BeEqualTo(readsValue);
    }

    // A message shows the name of the member a value is compared with, as what the member has may be a password.
    [Test]
    [Arguments(".GreaterThan(x => x.Name.Length)", "\"Name.Length\"")]
    [Arguments(".GreaterThan(x => x.Name.Length + 1)", "__rule0(__instance)")]
    [Arguments(".GreaterThan(2 + 3)", "2 + 3")]
    public async Task Should_Show_The_Name_Of_Another_Member(string calls, string shown)
    {
        var (chain, _, _) = Chain("Budget", calls);

        await chain.Rules.Single().Placeholders.Single().Expression.Should().BeEqualTo(shown);
    }

    // The type the rules are written into holds the pattern, numbered, and the manifest has what a schema states.
    [Test]
    public async Task Should_Hold_A_Pattern_In_A_Field()
    {
        var (chain, _, context) = Chain("Name", ".Matches(\"^[a-z]+$\").Matches(\"^A\", RegexOptions.IgnoreCase)");

        await context.Fields.Should().HaveCount(2);
        await context.Fields[0].Should().StartWith("private static readonly global::System.Text.RegularExpressions.Regex ValidateNamePattern0 = new(");
        await chain.Rules[0].Check.Should().EndWith(".Rule.MatchesInTime(__value, ValidateNamePattern0)");
        await chain.Rules[0].Manifest.Should().BeEqualTo("Matches(\"^[a-z]+$\")");
        await chain.Rules[0].NotPublished.Should().BeNull();
        // The expression of a field means nothing to who reads the message.
        await chain.Rules[0].Placeholders.Should().BeEmpty();
        await chain.Rules[1].Check.Should().EndWith(".Rule.MatchesInTime(__value, ValidateNamePattern1)");
    }

    [Test]
    public async Task Should_Say_Why_A_Pattern_Is_Not_Published()
    {
        var (chain, _, _) = Chain("Name", ".Matches(\"(?i)^a$\")");

        await chain.Rules.Single().Manifest.Should().BeEqualTo("Matches");
        await chain.Rules.Single().NotPublished!.Pattern.Should().BeEqualTo("(?i)^a$");
        await chain.Rules.Single().NotPublished!.Problem.Should().NotBeEmpty();
    }

    // A Regex of the application is used as it is.
    [Test]
    public async Task Should_Use_The_Regex_Of_The_Application()
    {
        var (chain, _, context) = Chain("Name", ".Matches(Own)");

        await context.Fields.Should().BeEmpty();
        await chain.Rules.Single().Check.Should().EndWith(".Rule.MatchesInTime(__value, Own)");
        await chain.Rules.Single().NotPublished.Should().BeNull();
    }
}
