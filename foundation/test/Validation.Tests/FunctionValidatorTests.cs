using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Validation;

using Validation.Tests.Types;

namespace Validation.Tests;

public class FunctionValidatorTests
{
    private static ServiceProvider Services() =>
        new ServiceCollection().AddSingleton<ICatalog, Catalog>().AddSingleton(TimeProvider.System).AddValidationTestsValidators().BuildServiceProvider(true);

    private static async Task<string[]> Codes(BuildLauncher.Request request)
    {
        await using var services = Services();
        await using var scope = services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IValidator<BuildLauncher.Request>>().ValidateAsync(request);
        return [.. result.Failures.Select(z => z.Path + ":" + z.Code),];
    }

    [Test]
    public async Task Should_Accept_A_Value_That_Meets_Its_Rules() => await ( await Codes(new()) ).Should().BeEquivalentTo(Array.Empty<string>(), CollectionOrdering.Matching);

    [Test]
    public async Task Should_Merge_The_Attributes_With_The_Function() => await ( await Codes(new() { Name = "", }) ).Should().BeEquivalentTo(["Name:NotEmpty", "Name:Matches"], CollectionOrdering.Matching);

    [Test]
    public async Task Should_Stop_A_Chain_At_Its_First_Failure()
    {
        await ( await Codes(new() { Name = "falcon heavy", }) ).Should().BeEquivalentTo(["Name:TooLong"], CollectionOrdering.Matching);
        await ( await Codes(new() { Name = "falcon", }) ).Should().BeEquivalentTo(["Name:Matches"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Use_The_Message_Code_Severity_And_Name_Of_The_Chain()
    {
        using var services = Services();
        using var scope = services.CreateScope();
        var result = await scope
                          .ServiceProvider.GetRequiredService<IValidator<BuildLauncher.Request>>()
                          .ValidateAsync(new() { Name = "Falcon Heavy", Serial = "nope", Seats = 3, });

        await result.Failures.Length.Should().BeEqualTo(3);
        await result.Failures[0].Message.Should().BeEqualTo("Name is over 10");
        await result.Failures[1].Severity.Should().BeEqualTo(ValidationSeverity.Warning);
        await result.Failures[2].Message.Should().BeEqualTo("Seat count must not be set");
        await result.Failures[2].Path.Should().BeEqualTo("Seats");
    }

    [Test]
    public async Task Should_Apply_Rules_Only_Under_Their_Condition()
    {
        await ( await Codes(new() { Kind = LauncherKind.Crewed, }) ).Should().BeEquivalentTo(["Seats:NotNull"], CollectionOrdering.Matching);
        await ( await Codes(new() { Kind = LauncherKind.Crewed, Seats = 9, }) ).Should().BeEquivalentTo(["Seats:InclusiveBetween"], CollectionOrdering.Matching);
        await ( await Codes(new() { Kind = LauncherKind.Crewed, Seats = 4, Engines = [], }) ).Should().BeEquivalentTo(Array.Empty<string>(), CollectionOrdering.Matching);
        await ( await Codes(new() { Engines = [], }) ).Should().BeEquivalentTo(["Engines:MinLength"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Compare_With_Another_Member_And_With_A_Service()
    {
        await ( await Codes(new() { Launched = new(2019, 1, 1), }) ).Should().BeEquivalentTo(["Launched:GreaterThanOrEqualTo"], CollectionOrdering.Matching);
        await ( await Codes(new() { Built = new(2999, 1, 1), }) ).Should().BeEquivalentTo(["Built:LessThanOrEqualTo"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Call_A_Method_A_Lambda_And_A_Rule_Over_The_Whole_Value()
    {
        await ( await Codes(new() { Budget = 15, Spent = 20, }) ).Should().BeEquivalentTo(["Budget:Must", "Budget:Overspent"], CollectionOrdering.Matching);
        await ( await Codes(new() { Budget = 10, Spent = 30, }) ).Should().BeEquivalentTo(["Budget:Overspent", ":WayOverspent"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Validate_Each_Item_Under_Its_Index()
    {
        await ( await Codes(new() { Tags = ["ok", "", "too long"], }) ).Should().BeEquivalentTo(["Tags:MaxLength", "Tags[1]:NotEmpty", "Tags[2]:MaxLength"], CollectionOrdering.Matching);
        await ( await Codes(new() { Engines = [new("Merlin", 1), new("Unknown", 0),], }) )
           .Should()
           .BeEquivalentTo(["Engines[1].Thrust:GreaterThan", "Engines[1].Name:UnknownEngine"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Wait_For_A_Rule_That_Waits()
    {
        using var services = Services();
        using var scope = services.CreateScope();
        var validator = scope.ServiceProvider.GetRequiredService<IValidator<Booking>>();

        await ( await validator.ValidateAsync(new("AB-1", "LC-39A")) ).IsValid.Should().BeTrue();

        var taken = await validator.ValidateAsync(new("TAKEN", "LC-40"));

        await taken.Failures.Select(z => z.Path + ":" + z.Code).ToArray().Should().BeEquivalentTo(["Serial:Taken", "Pad:Equal"], CollectionOrdering.Matching);

        var empty = await validator.ValidateAsync(new("", "LC-39A"));

        await empty.Failures.Select(z => z.Path + ":" + z.Code).ToArray().Should().BeEquivalentTo(["Serial:NotEmpty"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Pass_The_Cancellation_Token_To_A_Rule_That_Waits()
    {
        using var services = Services();
        using var scope = services.CreateScope();
        var validator = scope.ServiceProvider.GetRequiredService<IValidator<Booking>>();
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.That(async () => await validator.ValidateAsync(new("AB-1", null), cancelled.Token)).Throws<OperationCanceledException>();
    }

    [Test]
    public async Task Should_Wait_For_The_Rules_Of_A_Nested_Member()
    {
        using var services = Services();
        using var scope = services.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<IValidator<Manifest>>().ValidateAsync(new("", new("TAKEN", "LC-39A")));

        await result.Failures.Select(z => z.Path + ":" + z.Code).ToArray().Should().BeEquivalentTo(["Name:NotEmpty", "Booking.Serial:Taken"], CollectionOrdering.Matching);
    }
}
