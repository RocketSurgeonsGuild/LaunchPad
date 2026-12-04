using System.Text.RegularExpressions;

using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Validation.Tests.Types;

public interface ICatalog
{
    bool IsKnown(string name);
    ValueTask<bool> IsFree(string serial, CancellationToken cancellationToken);
}

public sealed class Catalog : ICatalog
{
    public bool IsKnown(string name) => name is "Merlin" or "Raptor";

    public async ValueTask<bool> IsFree(string serial, CancellationToken cancellationToken)
    {
        await Task.Yield();
        cancellationToken.ThrowIfCancellationRequested();
        return serial != "TAKEN";
    }
}

public sealed record Engine(string Name, double Thrust);

/// <summary>An operation in the shape the samples use: the request and the function that validates it in one static class.</summary>
public static partial class BuildLauncher
{
    [Validate]
    public sealed record Request
    {
        [NotEmpty]
        public string Name { get; init; } = "Falcon";

        public string? Serial { get; init; } = "AB-1";
        public LauncherKind Kind { get; init; } = LauncherKind.Cargo;
        public int? Seats { get; init; }
        public DateOnly Built { get; init; } = new(2020, 1, 1);
        public DateOnly? Launched { get; init; }
        public IReadOnlyList<Engine> Engines { get; init; } = [new("Merlin", 100),];
        public string[] Tags { get; init; } = [];
        public int Budget { get; init; } = 10;
        public int Spent { get; init; }
    }

    [GeneratedRegex("^[A-Z]{2}-[0-9]+$")]
    private static partial Regex SerialPattern { get; }

    private const int MostTags = 2;

    private static bool IsRound(int value) => value % 10 == 0;

    // A function validator: the builder, then what it needs.
    // Nothing calls it. In a build the rule methods the generator writes name it, so it is used; the lint job formats without building the
    // generator, sees an unused private method, and deletes it and then what only it used.
    [SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Read by the validation generator.")]
    private static void Validate(IValidationBuilder<Request> v, ICatalog catalog, TimeProvider time)
    {
        v.Ensure(x => x.Name).MaxLength(10).WithMessage("{Name} is over {Max}").WithCode("TooLong").Matches("^[A-Z]").StopOnFailure();
        v.Ensure(x => x.Serial).NotNull().Matches(SerialPattern).WithSeverity(ValidationSeverity.Warning);
        v.Ensure(x => x.Seats).NotNull().InclusiveBetween(1, 7).When(x => x.Kind == LauncherKind.Crewed);
        v.Ensure(x => x.Seats).Null().Unless(x => x.Kind == LauncherKind.Crewed).WithName("Seat count");
        v.Ensure(x => x.Built).LessThanOrEqualTo(_ => DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime));
        v.Ensure(x => x.Launched).GreaterThanOrEqualTo(x => x.Built);
        v.Ensure(x => x.Budget).Must(IsRound).Must((request, budget) => budget >= request.Spent).WithCode("Overspent");
        v.Ensure(x => x.Tags).MaxLength(MostTags);
        v.EnsureEach(x => x.Tags).NotEmpty().MaxLength(5);
        v.EnsureEach(
            x => x.Engines,
            engine =>
            {
                engine.Ensure(x => x.Thrust).GreaterThan(0);
                engine.Ensure(x => x.Name).Must(name => catalog.IsKnown(name)).WithCode("UnknownEngine");
            }
        );
        v.When(
            x => x.Kind == LauncherKind.Cargo,
            cargo =>
            {
                cargo.Ensure(x => x.Engines).MinLength(1);
                cargo.Ensure(x => x).Must(x => x.Spent <= x.Budget * 2).WithCode("WayOverspent");
            }
        );
    }
}

public sealed record Booking(string Serial, string? Pad);

/// <summary>A class validator: its dependencies are its constructor's.</summary>
internal sealed partial class BookingValidator(ICatalog catalog) : IValidatorDefinition<Booking>
{
    private readonly string _pad = "LC-39A";

    public void Validate(IValidationBuilder<Booking> v)
    {
        v.Ensure(x => x.Serial).NotEmpty().MustAsync(catalog.IsFree).WithCode("Taken").StopOnFailure();
        v.Ensure(x => x.Pad).Equal(_pad);
    }
}

/// <summary>Validated by attributes only, but a member of it is validated asynchronously, so it is too.</summary>
[Validate]
public sealed record Manifest([NotEmpty] string Name, [ValidateNested] Booking Booking);
