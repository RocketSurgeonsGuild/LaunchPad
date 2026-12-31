using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Validation.Tests.Contracts;

/// <summary>An interface whose member has a rule: every type that implements it is validated by it.</summary>
[Validate]
public interface IHasName
{
    [NotEmpty]
    [MaxLength(12)]
    string? Name { get; }
}

/// <summary>A base class with a rule from an attribute and one from a function.</summary>
[Validate]
public abstract partial class Vehicle
{
    [GreaterThan(0)]
    public int Wheels { get; set; } = 4;

    public string? Plate { get; set; } = "ABC-123";

    [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
    private static void Validate(IValidationBuilder<Vehicle> v) => v.Ensure(x => x.Plate).NotEmpty().Matches(PlatePattern());

    [System.Text.RegularExpressions.GeneratedRegex("^[A-Z]{3}-[0-9]{3}$")]
    private static partial System.Text.RegularExpressions.Regex PlatePattern();
}

/// <summary>What knows which post codes exist: a service a rule of <see cref="Address" /> takes.</summary>
public interface IPostCodes
{
    bool Exists(string postCode);
}

/// <summary>A type whose members another assembly copies with <c>[InheritFrom]</c>, rules and all.</summary>
[Validate]
public sealed partial class Address
{
    [NotEmpty]
    public string? City { get; set; } = "Portland";

    [MaxLength(8)]
    public string? PostCode { get; set; } = "97201";

    [NotEqual(Member = nameof(City))]
    public string? Country { get; set; } = "US";

    public string? Notes { get; set; }

    [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
    private static void Validate(IValidationBuilder<Address> v, IPostCodes postCodes)
    {
        v.Ensure(x => x.PostCode).Must(code => code is null || postCodes.Exists(code)).WithCode("UnknownPostCode").WithMessage("{Name} is not a post code");
        v.Ensure(x => x.Notes).Must((address, notes) => notes is null || notes != address.City).WithCode("NotesRepeatCity");
    }
}

/// <summary>A type the application adds rules to.</summary>
[Validate]
public sealed class Parcel
{
    [GreaterThan(0)]
    public int Weight { get; set; } = 1;

    public string? Label { get; set; } = "fragile";
}

/// <summary>A type with a rule that waits, which a type that copies its member inherits.</summary>
public sealed partial class Reservation
{
    public string? Code { get; set; } = "R-1";

    [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
    private static void Validate(IValidationBuilder<Reservation> v) =>
        v.Ensure(x => x.Code).NotEmpty().MustAsync(async (code, cancellationToken) =>
        {
            await Task.Yield();
            return code is null || code.StartsWith("R-", StringComparison.Ordinal);
        }).WithCode("NotAReservation");
}

/// <summary>A type whose rules are in the assembly that references this one, and lead back to it.</summary>
public sealed class Harbour
{
    public string? Name { get; set; } = "Kourou";
    public Voyage? Next { get; set; }
}

/// <summary>Two types that need each other's validators, one of them only by the rules another assembly has.</summary>
[Validate]
public sealed class Voyage
{
    [NotEmpty]
    public string? Name { get; set; } = "Outbound";

    [ValidateNested]
    public Harbour? To { get; set; }
}
