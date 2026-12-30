using System.Globalization;

using Rocket.Surgery.LaunchPad.Validation;

using ValidationResult = Rocket.Surgery.LaunchPad.Validation.ValidationResult;

namespace Validation.Tests;

public class ValidationSinkTests
{
    private static KeyValuePair<string, object?> Argument(string name, object? value) => new(name, value);

    [Test]
    public async Task Should_Be_Valid_With_No_Failures()
    {
        var result = new ValidationSink().ToResult();

        await result.IsValid.Should().BeTrue();
        await result.Failures.Length.Should().BeEqualTo(0);
        await default(ValidationResult).Failures.Length.Should().BeEqualTo(0);
        await ValidationResult.Valid.IsValid.Should().BeTrue();
    }

    [Test]
    public async Task Should_Fill_In_The_Message()
    {
        var sink = new ValidationSink();
        sink.Add("Name", "MaxLength", "{Name} must be at most {Max} characters long", ValidationSeverity.Error, Argument("Name", "Name"), Argument("Max", 30));
        var failure = sink.ToResult().Failures[0];

        await failure.Path.Should().BeEqualTo("Name");
        await failure.Code.Should().BeEqualTo("MaxLength");
        await failure.Message.Should().BeEqualTo("Name must be at most 30 characters long");
        await failure.Arguments[1].Value.Should().BeEqualTo(30);
    }

    [Test]
    public async Task Should_Put_Failures_Under_The_Member_And_Item_Entered()
    {
        var sink = new ValidationSink();
        var root = sink.Enter("Stages");
        var stages = sink.Enter(2);
        sink.Add("Thrust", "GreaterThan", "{Name} must be greater than {Other}", ValidationSeverity.Error);
        sink.Add("", "NotNull", "required", ValidationSeverity.Error);
        sink.Leave(stages);
        sink.Leave(root);
        sink.Add("", "Must", "whole value", ValidationSeverity.Error);

        var paths = sink.ToResult().Failures.Select(z => z.Path).ToArray();

        await paths.Should().BeEquivalentTo(["Stages[2].Thrust", "Stages[2]", ""], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Put_A_Nested_Result_Under_The_Current_Path()
    {
        var nested = new ValidationSink();
        nested.Add("Name", "NotEmpty", "{Name} must not be empty", ValidationSeverity.Error);

        var sink = new ValidationSink();
        var root = sink.Enter("Crew");
        sink.Add(nested.ToResult());
        sink.Leave(root);

        await sink.ToResult().Failures[0].Path.Should().BeEqualTo("Crew.Name");
    }

    [Test]
    public async Task Should_Be_Invalid_Only_For_Errors()
    {
        var sink = new ValidationSink();
        sink.Add("Name", "Short", "short", ValidationSeverity.Warning);
        sink.Add("Name", "Note", "note", ValidationSeverity.Info);

        await sink.HasErrors.Should().BeFalse();
        await sink.Count.Should().BeEqualTo(2);
        await sink.ToResult().IsValid.Should().BeTrue();
        await sink.ToResult().Failures.Length.Should().BeEqualTo(2);

        sink.Add("Name", "NotEmpty", "empty", ValidationSeverity.Error);

        await sink.HasErrors.Should().BeTrue();
        await sink.ToResult().IsInvalid.Should().BeTrue();
        await sink.ToResult().Errors.Count().Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Take_Its_Messages_From_The_Provider()
    {
        var sink = new ValidationSink(new Dutch());
        sink.Add("Name", "MaxLength", "{Name} must be at most {Max} characters long", ValidationSeverity.Error, Argument("Name", "Naam"), Argument("Max", 30));
        sink.Add("Name", "NotEmpty", "{Name} must not be empty", ValidationSeverity.Error, Argument("Name", "Naam"));

        var messages = sink.ToResult().Failures.Select(z => z.Message).ToArray();

        await messages.Should().BeEquivalentTo(["Naam mag hooguit 30 tekens lang zijn", "Naam must not be empty"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Format_Placeholders()
    {
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            await ValidationMessage.Format("no placeholders", []).Should().BeEqualTo("no placeholders");
            await ValidationMessage.Format("{Value:0.00} of {Max}", [Argument("Value", 1.5m), Argument("Max", 3)]).Should().BeEqualTo("1.50 of 3");
            await ValidationMessage.Format("{{literal}} {Value}", [Argument("Value", null)]).Should().BeEqualTo("{literal} ");
            await ValidationMessage.Format("{Unknown} and {unclosed", []).Should().BeEqualTo("{Unknown} and {unclosed");
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    private sealed class Dutch : IValidationMessageProvider
    {
        public string? GetTemplate(string code, string defaultTemplate) => code == "MaxLength" ? "{Name} mag hooguit {Max} tekens lang zijn" : null;
    }
}
