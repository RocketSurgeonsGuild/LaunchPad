using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using Validation.Tests.Contracts;
using Validation.Tests.Types;

namespace Validation.Tests;

/// <summary>What <see cref="Skipper" /> copies, the member that leads back to it among it.</summary>
[Validate]
public sealed class SkipperTemplate
{
    [NotEmpty]
    public string? Name { get; set; } = "Ada";

    [ValidateNested]
    public Yacht? Yacht { get; set; }
}

[InheritFrom<SkipperTemplate>]
[Validate]
public sealed partial class Skipper;

[Validate]
public sealed class Yacht
{
    [NotEmpty]
    public string? Name { get; set; } = "Sirius";

    [ValidateNested]
    public Skipper? Skipper { get; set; }
}

/// <summary>Whose rules <see cref="Buyer" /> includes.</summary>
[Validate]
public sealed class BuyerRules
{
    [NotEmpty]
    public string? Name { get; set; } = "Ada";

    [ValidateNested]
    public Purchase? Last { get; set; }
}

public sealed partial class Buyer
{
    public string? Name { get; set; } = "Ada";
    public Purchase? Last { get; set; }

    [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
    private static void Validate(IValidationBuilder<Buyer> v) => v.Include<BuyerRules>();
}

[Validate]
public sealed class Purchase
{
    [NotEmpty]
    public string? Name { get; set; } = "Fuel";

    [ValidateNested]
    public Buyer? Buyer { get; set; }
}

/// <summary>Holds the view model of another version of itself.</summary>
[Validate]
public sealed record Flight([property: NotEmpty] string Name, [property: ValidateNested] FlightModel? Draft = null);

[Mutable<Flight>]
public sealed partial class FlightModel;

/// <summary>The rules of a type of another assembly, which lead to a type there that leads back.</summary>
public static partial class HarbourRules
{
    [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
    private static void Validate(IValidationBuilder<Harbour> v)
    {
        v.Ensure(x => x.Name).NotEmpty();
        v.Ensure(x => x.Next).ValidateNested();
    }
}

/// <summary>
///     Two types whose validators need each other, over each of the ways a validator comes to need another. Only one of the two can be given the
///     other when it is made; were both, the services could make neither.
/// </summary>
public class CircularValidatorTests
{
    [Test]
    public async Task Should_Validate_Two_Types_That_Need_Each_Other_By_Inherited_Rules()
    {
        await ( await Codes(new Skipper { Name = "", Yacht = new() { Name = "", Skipper = new() { Name = "" } } }) ).Should().BeEquivalentTo(["Name:NotEmpty", "Yacht.Name:NotEmpty", "Yacht.Skipper.Name:NotEmpty"]);
        await ( await Codes(new Yacht { Name = "", Skipper = new() { Name = "", Yacht = new() { Name = "" } } }) ).Should().BeEquivalentTo(["Name:NotEmpty", "Skipper.Name:NotEmpty", "Skipper.Yacht.Name:NotEmpty"]);
        await ( await Codes(new SkipperTemplate { Name = "", Yacht = new() { Name = "" } }) ).Should().BeEquivalentTo(["Name:NotEmpty", "Yacht.Name:NotEmpty"]);
    }

    [Test]
    public async Task Should_Validate_Two_Types_That_Need_Each_Other_By_Included_Rules()
    {
        await ( await Codes(new Buyer { Name = "", Last = new() { Name = "", Buyer = new() { Name = "" } } }) ).Should().BeEquivalentTo(["Name:NotEmpty", "Last.Name:NotEmpty", "Last.Buyer.Name:NotEmpty"]);
        await ( await Codes(new Purchase { Name = "", Buyer = new() { Name = "", Last = new() { Name = "" } } }) ).Should().BeEquivalentTo(["Name:NotEmpty", "Buyer.Name:NotEmpty", "Buyer.Last.Name:NotEmpty"]);
    }

    [Test]
    public async Task Should_Validate_A_Type_And_The_View_Model_It_Holds()
    {
        await ( await Codes(new Flight("", new() { Name = "", Draft = new() { Name = "" } })) ).Should().BeEquivalentTo(["Name:NotEmpty", "Draft.Name:NotEmpty", "Draft.Draft.Name:NotEmpty"]);
        await ( await Codes(new FlightModel { Name = "", Draft = new() { Name = "" } }) ).Should().BeEquivalentTo(["Name:NotEmpty", "Draft.Name:NotEmpty"]);
    }

    [Test]
    public async Task Should_Validate_Two_Types_Of_A_Library_That_Need_Each_Other_By_The_Rules_Here()
    {
        await ( await Codes(new Harbour { Name = "", Next = new() { Name = "", To = new() { Name = "" } } }) ).Should().BeEquivalentTo(["Name:NotEmpty", "Next.Name:NotEmpty", "Next.To.Name:NotEmpty"]);
        await ( await Codes(new Voyage { Name = "", To = new() { Name = "", Next = new() { Name = "" } } }) ).Should().BeEquivalentTo(["Name:NotEmpty", "To.Name:NotEmpty", "To.Next.Name:NotEmpty"]);
    }

    private static async Task<string[]> Codes<T>(T value)
    {
        await using var services = new ServiceCollection()
                                  .AddSingleton<ICatalog, Catalog>()
                                  .AddSingleton<IPostCodes, PostCodes>()
                                  .AddSingleton(TimeProvider.System)
                                  .AddValidationTestsValidators()
                                  .BuildServiceProvider(true);
        await using var scope = services.CreateAsyncScope();
        // Services that need each other don't always throw: making them can also never end.
        var result = await Task.Run(async () => await scope.ServiceProvider.GetRequiredService<IValidator<T>>().ValidateAsync(value)).WaitAsync(TimeSpan.FromSeconds(30));
        return [.. result.Failures.Select(static z => z.Path + ":" + z.Code)];
    }
}
