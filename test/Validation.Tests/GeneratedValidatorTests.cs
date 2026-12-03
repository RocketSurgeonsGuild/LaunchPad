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

    private static string[] Codes<T>(T value)
    {
        using var services = Services();
        return [.. services.GetRequiredService<IValidate<T>>().Validate(value).Failures.Select(z => z.Path + ":" + z.Code),];
    }

    [Test]
    public async Task Should_Accept_A_Value_That_Meets_Its_Rules()
    {
        await Codes(new Launcher()).Should().BeEquivalentTo(Array.Empty<string>());
        await Codes(new Account()).Should().BeEquivalentTo(Array.Empty<string>());
    }

    [Test]
    public async Task Should_Report_Every_Rule_A_Member_Does_Not_Meet()
    {
        await Codes(new Launcher { Name = "ab", }).Should().BeEquivalentTo(["Name:MinLength", "Name:Matches"]);
        await Codes(new Launcher { Name = null, }).Should().BeEquivalentTo(["Name:NotEmpty"]);
        await Codes(new Launcher { Kind = (LauncherKind)9, Engines = 0, Price = -1.234m, })
           .Should()
           .BeEquivalentTo(["Kind:IsInEnum", "Engines:InclusiveBetween", "Price:GreaterThanOrEqualTo", "Price:PrecisionScale"]);
        await Codes(new Launcher { Tags = ["a", "b", "c"], Fins = 4, }).Should().BeEquivalentTo(["Fins:Must", "Tags:MaxLength"]);
    }

    [Test]
    public async Task Should_Parse_A_Constant_As_The_Type_Of_The_Member()
    {
        await Codes(new Launcher { Built = new(1999, 12, 31), }).Should().BeEquivalentTo(["Built:GreaterThanOrEqualTo"]);
        await Codes(new Launcher { Built = default, }).Should().BeEquivalentTo(["Built:NotDefault", "Built:GreaterThanOrEqualTo"]);
    }

    [Test]
    public async Task Should_Compare_A_Member_With_Another()
    {
        await Codes(new Launcher { Launched = new(2019, 1, 1), }).Should().BeEquivalentTo(["Launched:GreaterThanOrEqualTo"]);
        await Codes(new Launcher { Launched = new(2021, 1, 1), }).Should().BeEquivalentTo(Array.Empty<string>());
        await Codes(new Account { Password = "a", Confirmation = "b", }).Should().BeEquivalentTo(["Confirmation:Equal"]);
    }

    [Test]
    public async Task Should_Call_A_Method_Of_The_Value()
    {
        await Codes(new Launcher { Name = "Atlas", Nickname = "Atlas V", }).Should().BeEquivalentTo(["Nickname:Must"]);
        await Codes(new Launcher { Name = "Atlas", Nickname = "At", }).Should().BeEquivalentTo(Array.Empty<string>());
    }

    [Test]
    public async Task Should_Use_The_Message_Code_And_Severity_Of_The_Attribute()
    {
        using var services = Services();
        var result = services.GetRequiredService<IValidate<Launcher>>().Validate(new() { Name = "Falcon Heavy", Seats = 9, });

        await result.IsValid.Should().BeFalse();
        await result.Failures.Length.Should().BeEqualTo(2);
        await result.Failures[0].Code.Should().BeEqualTo("TooLong");
        await result.Failures[0].Message.Should().BeEqualTo("Name is longer than 10: Falcon Heavy");
        await result.Failures[1].Severity.Should().BeEqualTo(ValidationSeverity.Warning);
        await result.Failures[1].Message.Should().BeEqualTo("Seats must be greater than 0 and less than 8");

        var warning = services.GetRequiredService<IValidate<Launcher>>().Validate(new() { Seats = 9, });

        await warning.IsValid.Should().BeTrue();
        await warning.Failures.Length.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Validate_Nested_Values_And_Items_Under_Their_Path()
    {
        var rocket = new Launcher { Crew = new("", new("", new("Ada"))), Stages = [new(1), new(0), new(-1),], };

        await Codes(rocket).Should().BeEquivalentTo(["Crew.Captain:NotEmpty", "Crew.Backup.Captain:NotEmpty", "Stages[1].Thrust:GreaterThan", "Stages[2].Thrust:GreaterThan"]);
        await Codes(new Launcher { Stages = [], }).Should().BeEquivalentTo(["Stages:NotEmpty"]);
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

        await Codes(account)
           .Should()
           .BeEquivalentTo(
                [
                    "UserName:Length", "Notes:NotNull", "Email:EmailAddress", "Site:Url", "Age:InclusiveBetween", "Share:GreaterThan", "Pin:Matches",
                    "Roles:MinLength",
                ]
            );
        await Codes(new Account { UserName = " ", Share = 1, Pin = "1234", Roles = ["a", "b", "c", "d"], })
           .Should()
           .BeEquivalentTo(["UserName:NotEmpty", "UserName:Length", "Roles:MaxLength"]);
    }

    [Test]
    public async Task Should_Fill_A_DataAnnotations_Message_By_Position()
    {
        using var services = Services();
        var result = services.GetRequiredService<IValidate<Account>>().Validate(new() { UserName = "a", });

        await result.Failures[0].Message.Should().BeEqualTo("UserName must have 3 to 20 characters");
    }

    [Test]
    public async Task Should_Register_The_Validator_As_Both_Interfaces()
    {
        using var services = Services();
        var sync = services.GetRequiredService<IValidate<Launcher>>();
        var async = services.GetRequiredService<IValidateAsync<Launcher>>();

        await async.Should().BeSameReferenceAs(sync);
        await ( await async.ValidateAsync(new() { Name = "", }) ).IsInvalid.Should().BeTrue();
    }

    [Test]
    public async Task Should_Take_Messages_From_The_Provider_Registered()
    {
        using var services = Services(z => z.AddSingleton<IValidationMessageProvider, Shouting>());
        var result = services.GetRequiredService<IValidate<Launcher>>().Validate(new() { Name = "", });

        await result.Failures[0].Message.Should().BeEqualTo("Name MUST NOT BE EMPTY");
    }

    [Test]
    public async Task Should_Validate_Options()
    {
        using var services = Services(z => z.AddOptions<RetryOptions>().Configure(o => o.Attempts = 11));

        var exception = await Assert.That(() => services.GetRequiredService<IOptions<RetryOptions>>().Value).Throws<OptionsValidationException>();

        await exception!.Failures.Should().BeEquivalentTo(["Attempts: Attempts must be between 1 and 10", "Endpoint: Endpoint must not be empty"]);
    }

    [Test]
    public async Task Should_Not_Accept_Null() =>
        await Assert.That(() => new LauncherGeneratedValidator().Validate(null!)).Throws<ArgumentNullException>();

    [Test]
    public async Task Should_Say_Which_Validator_Is_Missing()
    {
        var exception = await Assert.That(() => new LauncherGeneratedValidator().Validate(new() { Crew = new("Ada"), })).Throws<InvalidOperationException>();

        await exception!.Message.Should().Contain("IValidate<Validation.Tests.Types.Crew>");
    }

    private sealed class Shouting : IValidationMessageProvider
    {
        public string? GetTemplate(string code, string defaultTemplate) => defaultTemplate.Replace("{Name}", "{NAME}").ToUpperInvariant().Replace("{NAME}", "{Name}");
    }
}
