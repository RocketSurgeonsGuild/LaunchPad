namespace Validation.Analyzers.Tests.Readers;

/// <summary>What the calls after <c>Ensure</c> make of a chain.</summary>
public class ChainReaderTests : FunctionReaderTest
{
    private const string Rule = "global::Rocket.Surgery.LaunchPad.Validation.Rules.Rule";

    [Test]
    public async Task Should_Add_A_Rule_For_Each_Extension_Method()
    {
        var (chain, into, context) = Chain("Name", ".NotEmpty().MaxLength(5)");

        await chain.Rules.Select(static z => z.Check).Should().BeEquivalentTo([$"{Rule}.NotEmpty(__value)", $"{Rule}.MaxLength(__value, 5)"], CollectionOrdering.Matching);
        await chain.Rules.Select(static z => z.Manifest).Should().BeEquivalentTo(["NotEmpty", "MaxLength(5)"], CollectionOrdering.Matching);
        await chain.Rules[1].Placeholders.Single().Expression.Should().BeEqualTo("5");
        await into.IsAsync.Should().BeFalse();
        await into.ReadsValue.Should().BeFalse();
        await context.Diagnostics.Should().BeEmpty();
    }

    // A method is called as it is. A lambda becomes a local function, and the rule method then waits where the rule does.
    [Test]
    [Arguments(".Must(IsRound)", "IsRound(__value)", "", false, false)]
    [Arguments(".Must(x => x > 1)", "__rule0(__value)", "bool __rule0(int x) => x > 1;", false, false)]
    [Arguments(".Must((request, x) => x > request.Name.Length)", "__rule0(__instance, __value)", "bool __rule0(global::Sample.Request request, int x) => x > request.Name.Length;", false, true)]
    [Arguments(".Must(_ => true)", "__rule0(__value)", "bool __rule0(int __discard0) => true;", false, false)]
    [Arguments(".MustAsync((x, token) => ValueTask.FromResult(x > 1))", "await __rule0(__value, __cancellationToken).ConfigureAwait(false)", "global::System.Threading.Tasks.ValueTask<bool> __rule0(int x, global::System.Threading.CancellationToken token) => ValueTask.FromResult(x > 1);", true, false)]
    [Arguments(".MustAsync(async (request, x, token) => await ValueTask.FromResult(x > 1))", "await __rule0(__instance, __value, __cancellationToken).ConfigureAwait(false)", "async global::System.Threading.Tasks.ValueTask<bool> __rule0(global::Sample.Request request, int x, global::System.Threading.CancellationToken token) => await ValueTask.FromResult(x > 1);", true, true)]
    public async Task Should_Read_A_Predicate(string calls, string check, string function, bool isAsync, bool readsValue)
    {
        var (chain, into, context) = Chain("Budget", calls);

        await chain.Rules.Single().Check.Should().BeEqualTo(check);
        await chain.Rules.Single().Code.Should().BeEqualTo("Must");
        await string.Join('\n', chain.Functions).Should().BeEqualTo(function);
        await into.IsAsync.Should().BeEqualTo(isAsync);
        await into.ReadsValue.Should().BeEqualTo(readsValue);
        await context.Diagnostics.Should().BeEmpty();
    }

    // The message, code and severity are the last rule's; a condition is that of every rule before it, and of none after it.
    [Test]
    public async Task Should_Change_The_Rules_Before_A_Call()
    {
        var (chain, _, context) = Chain(
            "Name",
            ".NotEmpty().WithMessage(\"none\").MaxLength(5).WithCode(\"Long\").WithSeverity(ValidationSeverity.Warning).When(x => x.Budget > 1).MinLength(2).WithSeverity(ValidationSeverity.Info).Unless(x => x.Budget > 9).WithName(\"Title\").StopOnFailure()"
        );

        await context.Diagnostics.Should().BeEmpty();
        await chain.DisplayName.Should().BeEqualTo("Title");
        await chain.StopsOnFailure.Should().BeTrue();
        await chain.Rules.Select(static z => $"{z.Severity} {string.Join('&', z.Conditions)}")
                   .Should()
                   .BeEquivalentTo(["Error __rule0(__instance)&!__rule1(__instance)", "Warning __rule0(__instance)&!__rule1(__instance)", "Info !__rule1(__instance)"], CollectionOrdering.Matching);
        await chain.Rules[0].Message.Should().BeEqualTo("none");
        await chain.Rules[1].Code.Should().BeEqualTo("Long");
    }

    // A reference may be null whatever its annotation says.
    [Test]
    [Arguments("Main", ".ValidateNested()", "global::Sample.Engine", false, true)]
    [Arguments("Slot", ".ValidateNested()", "global::Sample.Slot", false, false)]
    [Arguments("NextSlot", ".ValidateNested()", "global::Sample.Slot", false, true)]
    [Arguments("Engines", ".ValidateNested()", "global::Sample.Engine", true, true)]
    public async Task Should_Read_What_A_Member_Is_Validated_As(string member, string calls, string type, bool isCollection, bool canBeNull)
    {
        var (chain, into, context) = Chain(member, calls);

        await context.Diagnostics.Should().BeEmpty();
        await chain.Rules.Should().BeEmpty();
        await into.Nested!.Target.Should().BeEqualTo(type);
        await into.Nested.IsCollection.Should().BeEqualTo(isCollection);
        await into.Nested.CanBeNull.Should().BeEqualTo(canBeNull);
    }

    // What can't be read adds no rule: a rule left out in silence would let a wrong value through.
    [Test]
    [Arguments("Name", ".WithMessage(\"a\")", "LPAD3108: WithMessage changes the rule before it, and there is none")]
    [Arguments("Name", ".WithCode(\"a\")", "LPAD3108: WithCode changes the rule before it, and there is none")]
    [Arguments("Name", ".WithSeverity(ValidationSeverity.Info)", "LPAD3108: WithSeverity changes the rule before it, and there is none")]
    [Arguments("Name", ".WithName(Computed)", "LPAD3111: WithName takes a constant: the generator writes it into the validator")]
    [Arguments("Name", ".Matches(Computed)", "LPAD3111: Matches takes a constant: the generator writes it into the validator")]
    [Arguments("Name", ".Matches(\"a\", (RegexOptions)Computed.Length)", "LPAD3111: Matches takes a constant: the generator writes it into the validator")]
    [Arguments("Name", ".ToString()", "LPAD3108: 'ToString' is not a rule: the extension method that declares one carries a [ValidationRule]")]
    [Arguments("Name", ".ValidateNested()", "LPAD3106: 'Name' is marked for nested validation, but its type is not one a validator is written for")]
    [Arguments("Tags", ".ValidateNested()", "LPAD3106: 'Tags' is marked for nested validation, but its type is not one a validator is written for")]
    [Arguments("Main", ".ValidateNested().When(x => x.Budget > 1)", "LPAD3108: A member validated with ValidateNested can't be under a condition yet")]
    public async Task Should_Report_A_Call_It_Can_Not_Read(string member, string calls, string expected)
    {
        var (chain, _, context) = Chain(member, calls);

        await Messages(context.Diagnostics).Should().BeEquivalentTo([expected]);
        await chain.Rules.Should().BeEmpty();
    }

    [Test]
    [Arguments(".Missing()", "LPAD3108: 'Missing' doesn't resolve to a rule", "CS1061")]
    [Arguments(".GreaterThan(1)", "LPAD3108: 'GreaterThan' doesn't resolve to a rule", "CS")]
    public async Task Should_Report_A_Call_That_Does_Not_Compile(string calls, string expected, string error)
    {
        var (chain, _, context) = Chain("Name", calls, error);

        await Messages(context.Diagnostics).Should().BeEquivalentTo([expected]);
        await chain.Rules.Should().BeEmpty();
    }

    // The rule stays with its own message, and what can't be written is an error.
    [Test]
    public async Task Should_Report_A_Message_That_Is_Not_Constant()
    {
        var (chain, _, context) = Chain("Name", ".NotEmpty().WithMessage(Computed)");

        await Messages(context.Diagnostics).Single().Should().StartWith("LPAD3111: WithMessage takes a constant");
        await chain.Rules.Single().Code.Should().BeEqualTo("NotEmpty");
    }
}
