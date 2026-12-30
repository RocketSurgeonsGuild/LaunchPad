using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using Validation.Tests.Contracts;

namespace Validation.Tests.Types;

/// <summary>An interface whose rules a function declares.</summary>
public interface IPriced
{
    decimal Price { get; }
}

/// <summary>A base class whose member has a rule.</summary>
[Validate]
public abstract class Shape
{
    [GreaterThan(0d)]
    public double Area { get; init; } = 1;
}

/// <summary>A type with rules of its own, of its base class and of an interface.</summary>
[Validate]
public sealed class Square : Shape, IPriced
{
    [NotEmpty]
    public string? Label { get; init; } = "square";

    public decimal Price { get; init; } = 1m;
}

/// <summary>A type with no rules of its own: it is validated by what it derives from.</summary>
public sealed class Circle : Shape;

public static partial class PricedRules
{
    [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
    private static void Validate(IValidationBuilder<IPriced> v) => v.Ensure(x => x.Price).GreaterThan(0m);
}

/// <summary>A type that derives from a class and implements an interface of another assembly, both with rules.</summary>
public sealed class Car : Vehicle, IHasName
{
    public string? Name { get; set; } = "Mini";

    [InclusiveBetween(2, 5)]
    public int Doors { get; set; } = 3;
}

/// <summary>A type validated only by the rules of a class of another assembly.</summary>
public sealed class Truck : Vehicle;

/// <summary>
///     Everything at once: attributes, a function, a class validator, the rules of an interface, and the rules of the members
///     <c>[InheritFrom]</c> copies from a type of another assembly, one of which takes a service.
/// </summary>
[InheritFrom<Address>(Exclude = [nameof(Address.Notes),])]
[Validate]
public sealed partial class ShippingAddress : IHasName
{
    [MinLength(2)]
    public string? Name { get; set; } = "Ada";

    public string? Phone { get; set; } = "555-0100";

    public bool Express { get; set; }

    [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
    private static void Validate(IValidationBuilder<ShippingAddress> v) => v.Ensure(x => x.Phone).NotEmpty();
}

internal sealed partial class ShippingAddressValidator(ICatalog catalog) : IValidatorDefinition<ShippingAddress>
{
    public void Validate(IValidationBuilder<ShippingAddress> v) =>
        v.Ensure(x => x).Must(x => !x.Express || catalog.IsKnown(x.Name ?? "")).WithCode("ExpressNeedsAKnownName");
}

/// <summary>A type that copies a member whose rule waits: it is validated asynchronously only.</summary>
[InheritFrom<Reservation>]
public sealed partial class Hold;

/// <summary>A type whose own rules are about members <c>[InheritFrom]</c> copies, which it doesn't declare.</summary>
[InheritFrom<Address>(Exclude = [nameof(Address.Notes),])]
[Validate]
public sealed partial class Pickup
{
    [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
    private static void Validate(IValidationBuilder<Pickup> v) =>
        v.Ensure(x => x.City).MaxLength(10).Must((pickup, city) => city != pickup.Country).WithCode("CityIsNotTheCountry");
}

/// <summary>The application's own rules for a type of another assembly, which has rules there too.</summary>
public static partial class ParcelRules
{
    [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
    private static void Validate(IValidationBuilder<Parcel> v) => v.Ensure(x => x.Label).NotEmpty().MaxLength(10);
}

/// <summary>A type that takes the rules of the members it shares with another, with <c>Include</c>.</summary>
public sealed class Draft
{
    public string? City { get; set; } = "Portland";
    public string? PostCode { get; set; } = "97201";
    public int Country { get; set; }
}

public static partial class DraftRules
{
    [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
    private static void Validate(IValidationBuilder<Draft> v) => v.Include<Address>();
}

/// <summary>An immutable type, and the view model a form edits it with.</summary>
[Validate]
public sealed partial record Planet([property: NotEmpty, MaxLength(10)] string Name, [property: GreaterThanOrEqualTo(0)] int Moons, string? Star = null)
{
    [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
    private static void Validate(IValidationBuilder<Planet> v)
    {
        v.Ensure(x => x.Star).Must((planet, star) => star != planet.Name).WithCode("StarIsNotThePlanet");
        v.Ensure(x => x.Moons).LessThan(100);
    }
}

[Mutable<Planet>]
public sealed partial class PlanetModel;

public sealed class PostCodes : IPostCodes
{
    public bool Exists(string postCode) => postCode.StartsWith('9');
}
