using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Validation;

using Validation.Tests.Types;

namespace Validation.Tests;

public class GeneratedValidatorTests
{
    private static ServiceProvider Services(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection().AddValidationTestsValidators();
        configure?.Invoke(services);
        return services.BuildServiceProvider();
    }

    private static async Task<string[]> Codes<T>(T value)
    {
        await using var services = Services();
        var result = await services.GetRequiredService<IValidator<T>>().ValidateAsync(value);
        return [.. result.Failures.Select(z => z.Path + ":" + z.Code),];
    }

    [Test]
    public async Task Should_Accept_A_Value_That_Meets_Its_Rules()
    {
        await ( await Codes(new Launcher()) ).Should().BeEquivalentTo(Array.Empty<string>(), CollectionOrdering.Matching);
        await ( await Codes(new Account()) ).Should().BeEquivalentTo(Array.Empty<string>(), CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Report_Every_Rule_A_Member_Does_Not_Meet()
    {
        await ( await Codes(new Launcher { Name = "ab", }) ).Should().BeEquivalentTo(["Name:MinLength", "Name:Matches"], CollectionOrdering.Matching);
        await ( await Codes(new Launcher { Name = null, }) ).Should().BeEquivalentTo(["Name:NotEmpty"], CollectionOrdering.Matching);
        await ( await Codes(new Launcher { Kind = (LauncherKind)9, Engines = 0, Price = -1.234m, }) )
           .Should()
           .BeEquivalentTo(["Kind:IsInEnum", "Engines:InclusiveBetween", "Price:GreaterThanOrEqualTo", "Price:PrecisionScale"], CollectionOrdering.Matching);
        await ( await Codes(new Launcher { Tags = ["a", "b", "c"], Fins = 4, }) ).Should().BeEquivalentTo(["Fins:Must", "Tags:MaxLength"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Parse_A_Constant_As_The_Type_Of_The_Member()
    {
        await ( await Codes(new Launcher { Built = new(1999, 12, 31), }) ).Should().BeEquivalentTo(["Built:GreaterThanOrEqualTo"], CollectionOrdering.Matching);
        await ( await Codes(new Launcher { Built = default, }) ).Should().BeEquivalentTo(["Built:NotDefault", "Built:GreaterThanOrEqualTo"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Compare_A_Member_With_Another()
    {
        await ( await Codes(new Launcher { Launched = new(2019, 1, 1), }) ).Should().BeEquivalentTo(["Launched:GreaterThanOrEqualTo"], CollectionOrdering.Matching);
        await ( await Codes(new Launcher { Launched = new(2021, 1, 1), }) ).Should().BeEquivalentTo(Array.Empty<string>(), CollectionOrdering.Matching);
        await ( await Codes(new Account { Password = "a", Confirmation = "b", }) ).Should().BeEquivalentTo(["Confirmation:Equal"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Call_A_Method_Of_The_Value()
    {
        await ( await Codes(new Launcher { Name = "Atlas", Nickname = "Atlas V", }) ).Should().BeEquivalentTo(["Nickname:Must"], CollectionOrdering.Matching);
        await ( await Codes(new Launcher { Name = "Atlas", Nickname = "At", }) ).Should().BeEquivalentTo(Array.Empty<string>(), CollectionOrdering.Matching);
    }

    // Neither the message nor its arguments have the value of a member: both of these are passwords.
    [Test]
    public async Task Should_Name_The_Member_A_Value_Is_Compared_With()
    {
        using var services = Services();
        var result = await services.GetRequiredService<IValidator<Account>>().ValidateAsync(new() { Password = "hunter2", Confirmation = "hunter3", });

        var error = ( await result.ToUnprocessableEntity().Errors["Confirmation"].Should().HaveSingleItem() )!;
        await error.Message.Should().BeEqualTo("Confirmation must be equal to Password");
        await error.Arguments.Select(z => z.Key + "=" + z.Value).Should().BeEquivalentTo(["Name=Confirmation", "Other=Password"]);
    }

    [Test]
    public async Task Should_Use_The_Message_Code_And_Severity_Of_The_Attribute()
    {
        using var services = Services();
        var result = await services.GetRequiredService<IValidator<Launcher>>().ValidateAsync(new() { Name = "Falcon Heavy", Seats = 9, });

        await result.IsValid.Should().BeFalse();
        await result.Failures.Length.Should().BeEqualTo(2);
        await result.Failures[0].Code.Should().BeEqualTo("TooLong");
        await result.Failures[0].Message.Should().BeEqualTo("Name is longer than 10: Falcon Heavy");
        await result.Failures[1].Severity.Should().BeEqualTo(ValidationSeverity.Warning);
        await result.Failures[1].Message.Should().BeEqualTo("Seats must be greater than 0 and less than 8");

        var warning = await services.GetRequiredService<IValidator<Launcher>>().ValidateAsync(new() { Seats = 9, });

        await warning.IsValid.Should().BeTrue();
        await warning.Failures.Length.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Validate_Nested_Values_And_Items_Under_Their_Path()
    {
        var rocket = new Launcher { Crew = new("", new("", new("Ada"))), Stages = [new(1), new(0), new(-1),], };

        await ( await Codes(rocket) ).Should().BeEquivalentTo(["Crew.Captain:NotEmpty", "Crew.Backup.Captain:NotEmpty", "Stages[1].Thrust:GreaterThan", "Stages[2].Thrust:GreaterThan"], CollectionOrdering.Matching);
        await ( await Codes(new Launcher { Stages = [], }) ).Should().BeEquivalentTo(["Stages:NotEmpty"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Not_Validate_A_Type_That_Does_Not_Say_Validate()
    {
        await using var services = Services();
        await Assert.That(services.GetService<IValidator<Ledger>>()).IsNull();
    }

    [Test]
    public async Task Should_Compile_The_DataAnnotations_Attributes()
    {
        var account = new Account
        {
            UserName = "a",
            Notes = null,
            Email = "nope",
            Site = "nope",
            Age = 17,
            Share = 0,
            Pin = "12345",
            Roles = [],
        };

        await ( await Codes(account) )
           .Should()
           .BeEquivalentTo(
                [
                    "UserName:Length", "Notes:NotNull", "Email:EmailAddress", "Site:Url", "Age:InclusiveBetween", "Share:GreaterThan", "Pin:Matches",
                    "Roles:MinLength",
                ]
            , CollectionOrdering.Matching);
        await ( await Codes(new Account { UserName = " ", Share = 1, Pin = "1234", Roles = ["a", "b", "c", "d"], }) )
           .Should()
           .BeEquivalentTo(["UserName:NotEmpty", "UserName:Length", "Roles:MaxLength"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Fill_A_DataAnnotations_Message_By_Position()
    {
        using var services = Services();
        var result = await services.GetRequiredService<IValidator<Account>>().ValidateAsync(new() { UserName = "a", });

        await result.Failures[0].Message.Should().BeEqualTo("UserName must have 3 to 20 characters");
    }

    [Test]
    public async Task Should_Answer_At_Once_When_No_Rule_Waits()
    {
        using var services = Services();
        var validator = services.GetRequiredService<IValidator<Launcher>>();

        var pending = validator.ValidateAsync(new() { Name = "", });

        await pending.IsCompletedSuccessfully.Should().BeTrue();
        await ( await pending ).IsInvalid.Should().BeTrue();
        await services.GetRequiredService<IValidateMembers<Launcher>>().Should().BeSameReferenceAs(validator);
    }

    [Test]
    public async Task Should_Not_Run_The_Rules_Once_Cancelled()
    {
        using var services = Services();
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        var pending = services.GetRequiredService<IValidator<Launcher>>().ValidateAsync(new() { Name = "", }, cancelled.Token);

        await pending.IsCanceled.Should().BeTrue();
    }

    [Test]
    public async Task Should_Take_Messages_From_The_Provider_Registered()
    {
        using var services = Services(z => z.AddSingleton<IValidationMessageProvider, Shouting>());
        var result = await services.GetRequiredService<IValidator<Launcher>>().ValidateAsync(new() { Name = "", });

        await result.Failures[0].Message.Should().BeEqualTo("Name MUST NOT BE EMPTY");
    }

    [Test]
    public async Task Should_Validate_Options()
    {
        using var services = Services(z => z.AddOptions<RetryOptions>().Configure(o => o.Attempts = 11));

        var exception = await Assert.That(() => services.GetRequiredService<IOptions<RetryOptions>>().Value).Throws<OptionsValidationException>();

        await exception!.Failures.Should().BeEquivalentTo(["Attempts: Attempts must be between 1 and 10", "Endpoint: Endpoint must not be empty"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Not_Accept_Null()
    {
        using var services = Services();
        using var scope = services.CreateScope();
        var validator = scope.ServiceProvider.GetRequiredService<IValidator<Launcher>>();

        await Assert.That(() => validator.ValidateAsync(null!).AsTask()).Throws<ArgumentNullException>();
    }

    // The validators of a validator's members are given to its constructor.
    [Test]
    public async Task Should_Be_Made_With_The_Validators_Of_Its_Members()
    {
        var parameters = typeof(LauncherGeneratedValidator).GetConstructors().Single().GetParameters().Select(z => z.ParameterType);

        await parameters.Should().BeEquivalentTo([typeof(IValidator<Crew>), typeof(IValidator<Stage>), typeof(IValidationMessageProvider)]);
    }

    // A type with a member of its own type can't be given its own validator: it asks the service provider for it when it gets there.
    [Test]
    public async Task Should_Say_Which_Validator_Is_Missing()
    {
        var exception = await Assert.That(async () => await new CrewGeneratedValidator().ValidateAsync(new("Ada", new("Grace")))).Throws<InvalidOperationException>();

        await exception!.Message.Should().Contain("IValidator<Validation.Tests.Types.Crew>");
    }

    private sealed class Shouting : IValidationMessageProvider
    {
        public string? GetTemplate(string code, string defaultTemplate) => defaultTemplate.Replace("{Name}", "{NAME}").ToUpperInvariant().Replace("{NAME}", "{Name}");
    }
}
