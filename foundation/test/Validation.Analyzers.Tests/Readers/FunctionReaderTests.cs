namespace Validation.Analyzers.Tests.Readers;

/// <summary>What the statements of a <c>Validate</c> are, and what is written for a chain.</summary>
public class FunctionReaderTests : FunctionReaderTest
{
    // What the manifest says of a rule: a schema states only one that always holds, and is about the member or each of its items.
    [Test]
    [Arguments("v.Ensure(x => x.Name).NotEmpty();", "Name: NotEmpty")]
    [Arguments("v.Ensure(x => x.Name).NotEmpty().When(x => x.Budget > 1);", "Name: when NotEmpty")]
    [Arguments("v.Ensure(x => x.Name).NotEmpty().WithSeverity(ValidationSeverity.Warning);", "Name: when NotEmpty")]
    [Arguments("v.When(x => x.Budget > 1, y => y.Ensure(x => x.Name).NotEmpty());", "Name: when NotEmpty")]
    [Arguments("v.EnsureEach(x => x.Tags).NotEmpty();", "Tags: each NotEmpty")]
    [Arguments("v.EnsureEach(x => x.Engines, y => y.Ensure(x => x.Name).NotEmpty());", "Engines: each when NotEmpty")]
    [Arguments("v.EnsureEach(x => x.Engines, y => y.Ensure(x => x).Must(x => x.Thrust > 1));", "Engines: each Must")]
    [Arguments("v.Ensure(x => x.Name).NotEmpty(); v.Ensure(x => x.Budget).GreaterThan(1); v.Ensure(x => x.Name).MaxLength(5);", "Name: NotEmpty, MaxLength(5)|Budget: GreaterThan(1)")]
    public async Task Should_Say_What_A_Rule_Is_About(string body, string expected)
    {
        var result = Read(body);

        await result.Diagnostics.Should().BeEmpty();
        await string.Join('|', result.Model!.Members.Select(static z => $"{z.Member}: {string.Join(", ", z.Manifest)}")).Should().BeEqualTo(expected);
    }

    [Test]
    public async Task Should_Write_The_Conditions_Of_A_Group_Before_The_Rule_S_Own()
    {
        var result = Read("v.When(x => x.Budget > 1, y => y.Unless(x => x.Budget > 9, z => z.Ensure(x => x.Name).NotEmpty().When(x => x.Budget > 5).StopOnFailure()));");

        await result.Model!.Members.Single().Body.Should().Contain("if (__sink.Count == __start && __rule1(__instance) && !__rule2(__instance) && __rule0(__instance) && !global::Rocket.Surgery.LaunchPad.Validation.Rules.Rule.NotEmpty(__value))");
    }

    [Test]
    public async Task Should_Write_A_Loop_For_Each_Collection()
    {
        var result = Read("v.EnsureEach(x => x.Tags).NotEmpty(); v.EnsureEach(x => x.Tags).MaxLength(5);");

        var body = result.Model!.Members.Single().Body;
        await body.Should().Contain("foreach (var __item1 in __items1)");
        await body.Should().Contain("foreach (var __item2 in __items2)");
        await body.Should().Contain("Rule.MaxLength(__item2, 5)");
    }

    // The pattern is only left out of a document that would state it.
    [Test]
    [Arguments("v.Ensure(x => x.Name).Matches(\"(?i)^a$\");", "LPAD3113")]
    [Arguments("v.Ensure(x => x.Name).Matches(\"(?i)^a$\").When(x => x.Budget > 1);", "")]
    [Arguments("var name = 1;", "LPAD3107")]
    [Arguments("v.ToString();", "LPAD3108")]
    [Arguments("Console.WriteLine();", "LPAD3107")]
    [Arguments("v.When(x => x.Budget > 1, Group);", "LPAD3108")]
    [Arguments("v.When(x => x.Budget > 1, y => y.Include<Engine>());", "LPAD3108")]
    [Arguments("v.Include<DayOfWeek>();", "LPAD3108")]
    [Arguments("v.EnsureEach(x => x.Engines).ValidateNested();", "LPAD3108")]
    [Arguments("v.Ensure(x => x).ValidateNested();", "LPAD3108")]
    public async Task Should_Report_What_It_Can_Not_Read(string body, string expected)
    {
        var result = Read(body + " static void Group(IValidationBuilder<Request> group) { }");

        // The local function is no call of the builder either.
        await string.Join(' ', result.Diagnostics.Select(static z => z.Descriptor.Id)).Should().BeEqualTo($"{expected} LPAD3107".Trim());
    }
}
