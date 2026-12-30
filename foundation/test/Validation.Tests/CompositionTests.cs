using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Validation;

using Validation.Tests.Contracts;
using Validation.Tests.Types;

namespace Validation.Tests;

/// <summary>
///     The rules a type has from elsewhere: its base classes and interfaces, the types <c>[InheritFrom]</c> and <c>Include</c> take
///     members' rules from, the type a <c>[Mutable]</c> view model is of, and the rules another assembly declares for it.
/// </summary>
public class CompositionTests
{
    private static ServiceProvider Services() =>
        new ServiceCollection()
           .AddSingleton<ICatalog, Catalog>()
           .AddSingleton<IPostCodes, PostCodes>()
           .AddSingleton(TimeProvider.System)
           .AddValidationTestsValidators()
           .BuildServiceProvider(true);

    private static async Task<string[]> Codes<T>(T value)
    {
        await using var services = Services();
        await using var scope = services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IValidator<T>>().ValidateAsync(value);
        return [.. result.Failures.Select(z => z.Path + ":" + z.Code),];
    }

    private static string[] MemberCodes<T>(T value, string member)
    {
        using var services = Services();
        using var scope = services.CreateScope();
        var validator = scope.ServiceProvider.GetRequiredService<IValidateMembers<T>>();
        return validator.TryValidateMember(value, member, out var result) ? [.. result.Failures.Select(z => z.Path + ":" + z.Code),] : ["(waits)",];
    }

    [Test]
    public async Task Should_Apply_The_Rules_Of_A_Base_Class_And_An_Interface()
    {
        await ( await Codes(new Square()) ).Should().BeEquivalentTo(Array.Empty<string>(), CollectionOrdering.Matching);
        await ( await Codes(new Square { Area = 0, Price = 0, Label = "", }) ).Should().BeEquivalentTo(["Area:GreaterThan", "Price:GreaterThan", "Label:NotEmpty"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Validate_A_Type_That_Only_Derives_From_One_With_Rules()
    {
        await ( await Codes(new Circle()) ).Should().BeEquivalentTo(Array.Empty<string>(), CollectionOrdering.Matching);
        await ( await Codes(new Circle { Area = -1, }) ).Should().BeEquivalentTo(["Area:GreaterThan"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Validate_A_Value_As_Its_Interface()
    {
        await ( await Codes<IPriced>(new Square { Price = 0, Label = "", }) ).Should().BeEquivalentTo(["Price:GreaterThan"], CollectionOrdering.Matching);
        await ( await Codes<Shape>(new Square { Area = 0, Label = "", }) ).Should().BeEquivalentTo(["Area:GreaterThan"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Apply_The_Rules_Of_A_Base_Class_And_An_Interface_Of_Another_Assembly()
    {
        await ( await Codes(new Car()) ).Should().BeEquivalentTo(Array.Empty<string>(), CollectionOrdering.Matching);
        await ( await Codes(new Car { Wheels = 0, Plate = "nope", Name = "", Doors = 9, }) )
             .Should()
             .BeEquivalentTo(["Wheels:GreaterThan", "Plate:Matches", "Name:NotEmpty", "Doors:InclusiveBetween"], CollectionOrdering.Matching);
        await ( await Codes(new Truck { Plate = "", }) ).Should().BeEquivalentTo(["Plate:NotEmpty", "Plate:Matches"], CollectionOrdering.Matching);
    }

    // Attributes, a function, a class validator, an interface's rules and [InheritFrom] from another assembly: one validator, every rule once.
    [Test]
    public async Task Should_Merge_Every_Source_Of_Rules_Into_One_Validator()
    {
        // The members copied from another assembly don't bring their initializers.
        await ( await Codes(new ShippingAddress { City = "Portland", PostCode = "97201", Country = "US", }) ).Should().BeEquivalentTo(Array.Empty<string>(), CollectionOrdering.Matching);
        await ( await Codes(
                  new ShippingAddress
                  {
                      Name = "", City = "", PostCode = "10001", Country = "", Phone = "", Express = true,
                  }
              ) )
             .Should()
             .BeEquivalentTo(
                  [
                      "Name:NotEmpty",
                      "Name:MinLength",
                      "City:NotEmpty",
                      "PostCode:UnknownPostCode",
                      "Country:NotEqual",
                      "Phone:NotEmpty",
                      ":ExpressNeedsAKnownName",
                  ]
              , CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Carry_The_Message_And_The_Placeholders_Of_An_Inherited_Rule()
    {
        using var services = Services();
        using var scope = services.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<IValidator<ShippingAddress>>().ValidateAsync(new() { City = "Portland", PostCode = "123456789", });

        await result.Failures.Select(z => z.Message).Should().BeEquivalentTo(["PostCode must be at most 8 characters long", "PostCode is not a post code"], CollectionOrdering.Matching);
        await result.Failures[0].Arguments.Single(z => z.Key == "Max").Value.Should().BeEqualTo(8);
    }

    [Test]
    public async Task Should_Wait_For_An_Inherited_Rule()
    {
        using var services = Services();
        var validator = services.GetRequiredService<IValidator<Hold>>();

        await ( await validator.ValidateAsync(new() { Code = "R-7", }) ).IsValid.Should().BeTrue();
        var result = await validator.ValidateAsync(new() { Code = "X-1", });
        await result.Failures.Select(z => z.Path + ":" + z.Code).Should().BeEquivalentTo(["Code:NotAReservation"], CollectionOrdering.Matching);
    }

    // The copied member's rules, then those the copying type's own function declares for it.
    [Test]
    public async Task Should_Apply_A_Function_That_Names_A_Copied_Member()
    {
        await MemberCodes(new Pickup { City = "Portland", }, "City").Should().BeEquivalentTo(Array.Empty<string>(), CollectionOrdering.Matching);
        await MemberCodes(new Pickup { City = "", Country = "", }, "City").Should().BeEquivalentTo(["City:NotEmpty", "City:CityIsNotTheCountry"], CollectionOrdering.Matching);
        await MemberCodes(new Pickup { City = "San Francisco", }, "City").Should().BeEquivalentTo(["City:MaxLength"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Include_The_Rules_Of_The_Members_Shared_With_Another_Type()
    {
        await ( await Codes(new Draft()) ).Should().BeEquivalentTo(Array.Empty<string>(), CollectionOrdering.Matching);
        await ( await Codes(new Draft { City = "", PostCode = "10001", }) ).Should().BeEquivalentTo(["City:NotEmpty", "PostCode:UnknownPostCode"], CollectionOrdering.Matching);
    }

    // The library's rules and the application's, once each, through the one validator the application registers.
    [Test]
    public async Task Should_Compose_The_Rules_Two_Assemblies_Declare_For_One_Type()
    {
        await ( await Codes(new Parcel()) ).Should().BeEquivalentTo(Array.Empty<string>(), CollectionOrdering.Matching);
        await ( await Codes(new Parcel { Weight = 0, Label = "", }) ).Should().BeEquivalentTo(["Weight:GreaterThan", "Label:NotEmpty"], CollectionOrdering.Matching);
        await ( await Codes(new Parcel { Label = "this way up", }) ).Should().BeEquivalentTo(["Label:MaxLength"], CollectionOrdering.Matching);

        using var services = Services();
        await services.GetServices<IValidator<Parcel>>().Count().Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Validate_A_View_Model_As_The_Type_It_Makes()
    {
        await ( await Codes(new PlanetModel { Name = "Earth", Moons = 1, }) ).Should().BeEquivalentTo(Array.Empty<string>(), CollectionOrdering.Matching);
        await ( await Codes(new PlanetModel { Name = "", Moons = 200, Star = "", }) )
             .Should()
             .BeEquivalentTo(["Name:NotEmpty", "Moons:LessThan", "Star:StarIsNotThePlanet"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Validate_One_Member_Of_A_View_Model_Without_Making_The_Type()
    {
        // Name is not set: the type could not be made, and the member is still validated.
        await MemberCodes(new PlanetModel { Moons = -1, }, "Moons").Should().BeEquivalentTo(["Moons:GreaterThanOrEqualTo"], CollectionOrdering.Matching);
        await MemberCodes(new PlanetModel { Moons = 200, }, "Moons").Should().BeEquivalentTo(["Moons:LessThan"], CollectionOrdering.Matching);
        await MemberCodes(new PlanetModel { Name = "A very long name", }, "Name").Should().BeEquivalentTo(["Name:MaxLength"], CollectionOrdering.Matching);

        // A rule that reads the whole value is left to the validation of the whole view model.
        await MemberCodes(new PlanetModel { Name = "Sol", Star = "Sol", }, "Star").Should().BeEquivalentTo(Array.Empty<string>(), CollectionOrdering.Matching);
        await MemberCodes(new PlanetModel(), "Nothing").Should().BeEquivalentTo(Array.Empty<string>(), CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Validate_One_Member_With_The_Rules_Of_Everything_The_Type_Is()
    {
        await MemberCodes(new Car { Name = "", Wheels = 0, }, "Name").Should().BeEquivalentTo(["Name:NotEmpty"], CollectionOrdering.Matching);
        await MemberCodes(new Car { Name = "", Wheels = 0, }, "Wheels").Should().BeEquivalentTo(["Wheels:GreaterThan"], CollectionOrdering.Matching);
        await MemberCodes(new ShippingAddress { Name = "", }, "Name").Should().BeEquivalentTo(["Name:NotEmpty", "Name:MinLength"], CollectionOrdering.Matching);
        await MemberCodes(new Planet("Sol", 1, "Sol"), "Star").Should().BeEquivalentTo(["Star:StarIsNotThePlanet"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Say_When_A_Member_Is_Validated_Asynchronously()
    {
        using var services = Services();
        var validator = services.GetRequiredService<IValidateMembers<Hold>>();

        await validator.TryValidateMember(new() { Code = "X-1", }, "Code", out _).Should().BeFalse();
        var result = await validator.ValidateMemberAsync(new() { Code = "X-1", }, "Code");
        await result.Failures.Select(z => z.Code).Should().BeEquivalentTo(["NotAReservation"], CollectionOrdering.Matching);
    }
}
