using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Validation.Tests;

/// <summary>
///     The builder is only ever read by the generator, so what there is to prove here is that the rules a validator declares compile against
///     the member types they are meant for.
/// </summary>
public class BuilderTests
{
    private enum Kind
    {
        Cargo,
        Crewed,
    }

    private sealed record Stage(double Thrust, string? Name);

    private sealed record Rocket(
        string Name,
        string? Nickname,
        Kind Kind,
        Kind? Backup,
        int Engines,
        int? Seats,
        decimal Price,
        DateOnly Built,
        DateOnly? Launched,
        IReadOnlyList<Stage> Stages,
        string[] Tags,
        Stage? Booster
    );

    private static void Validate(IValidationBuilder<Rocket> v, TimeProvider time)
    {
        v.Ensure(x => x.Name).NotEmpty().MinLength(3).MaxLength(30).Matches("^[A-Z]").WithMessage("{Name} must start with a capital").WithCode("Capital");
        v.Ensure(x => x.Nickname).Length(1, 10).NotEqual(x => x.Name).WithSeverity(ValidationSeverity.Warning);
        v.Ensure(x => x.Kind).IsInEnum();
        v.Ensure(x => x.Backup).IsInEnum().NotEqual(x => x.Kind);
        v.Ensure(x => x.Engines).GreaterThan(0).LessThanOrEqualTo(33).StopOnFailure();
        v.Ensure(x => x.Seats).NotNull().InclusiveBetween(1, 7).When(x => x.Kind == Kind.Crewed);
        v.Ensure(x => x.Price).PrecisionScale(12, 2).GreaterThanOrEqualTo(0m);
        v.Ensure(x => x.Built).NotDefault().LessThan(_ => DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime));
        v.Ensure(x => x.Launched).GreaterThanOrEqualTo(x => x.Built).Unless(x => x.Launched is null);
        v.Ensure(x => x.Stages).NotEmpty().MaxLength(4);
        v.EnsureEach(x => x.Stages, stage => stage.Ensure(x => x.Thrust).ExclusiveBetween(0, 10_000));
        v.EnsureEach(x => x.Tags).NotEmpty().MaxLength(20);
        v.Ensure(x => x.Booster).ValidateNested().WithName("First stage");
        v.Ensure(x => x).Must(x => x.Engines >= x.Stages.Count).MustAsync((_, _) => ValueTask.FromResult(true));
        v.When(x => x.Kind == Kind.Cargo, cargo => cargo.Ensure(x => x.Seats).Null());
        v.Unless(x => x.Kind == Kind.Cargo, crewed => crewed.Ensure(x => x.Name).Must((rocket, name) => name != rocket.Nickname));
    }

    [Test]
    public async Task Should_Declare_Rules_For_Every_Kind_Of_Member()
    {
        Action<IValidationBuilder<Rocket>, TimeProvider> validate = Validate;

        await validate.Should().NotBeNull();
    }
}
