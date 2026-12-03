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
}

public sealed record Booking(string Serial, string? Pad);

/// <summary>A class validator: its dependencies are its constructor's.</summary>
internal sealed partial class BookingValidator(ICatalog catalog) : IValidator<Booking>
{
    private readonly string _pad = "LC-39A";

    public void Validate(IValidationBuilder<Booking> v)
    {
        v.Ensure(x => x.Serial).NotEmpty().MustAsync(catalog.IsFree).WithCode("Taken").StopOnFailure();
        v.Ensure(x => x.Pad).Equal(_pad);
    }
}

/// <summary>Validated by attributes only, but a member of it is validated asynchronously, so it is too.</summary>
public sealed record Manifest([NotEmpty] string Name, [ValidateNested] Booking Booking);
