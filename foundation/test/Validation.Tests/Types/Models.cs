using System.Collections.Immutable;

using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using DataAnnotations = System.ComponentModel.DataAnnotations;

namespace Validation.Tests.Types;

public enum LauncherKind
{
    Cargo = 1,
    Crewed = 2,
}

/// <summary>A type validated by LaunchPad's rule attributes: every shape of rule an attribute declares.</summary>
[Validate]
public sealed record Launcher
{
    [NotEmpty]
    [MinLength(3)]
    [MaxLength(10, Message = "{Name} is longer than {Max}: {Value}", Code = "TooLong")]
    [Matches("^[A-Z]")]
    public string? Name { get; init; } = "Falcon";

    [IsInEnum]
    public LauncherKind Kind { get; init; } = LauncherKind.Cargo;

    [InclusiveBetween(1, 33)]
    public int Engines { get; init; } = 9;

    [GreaterThanOrEqualTo(0)]
    [PrecisionScale(8, 2)]
    public decimal Price { get; init; } = 100m;

    [NotDefault]
    [GreaterThanOrEqualTo("2000-01-01")]
    public DateOnly Built { get; init; } = new(2020, 1, 1);

    [GreaterThanOrEqualTo(Member = nameof(Built))]
    public DateOnly? Launched { get; init; }

    [ExclusiveBetween(0, 8, Severity = ValidationSeverity.Warning)]
    public int? Seats { get; init; }

    [Must(nameof(IsOdd))]
    public int Fins { get; init; } = 3;

    [Must(nameof(IsShort))]
    public string? Nickname { get; init; }

    [MaxLength(2)]
    public ImmutableArray<string> Tags { get; init; } = [];

    [ValidateNested]
    public Crew? Crew { get; init; }

    [NotEmpty]
    [ValidateNested]
    public IReadOnlyList<Stage> Stages { get; init; } = [new(1),];

    public static bool IsOdd(int value) => value % 2 == 1;

    internal bool IsShort(string? value) => value is null || value.Length < ( Name?.Length ?? 0 );
}

[Validate]
public readonly record struct Stage([property: GreaterThan(0d)] double Thrust);

[Validate]
public sealed record Crew([NotEmpty] string Captain, [property: ValidateNested] Crew? Backup = null);

/// <summary>A type validated by the System.ComponentModel.DataAnnotations attributes the generator compiles.</summary>
[Validate]
public sealed class Account
{
    [DataAnnotations.Required]
    [DataAnnotations.StringLength(20, MinimumLength = 3, ErrorMessage = "{0} must have {1} to {2} characters")]
    public string? UserName { get; set; } = "ada";

    [DataAnnotations.Required(AllowEmptyStrings = true)]
    public string? Notes { get; set; } = "";

    [DataAnnotations.EmailAddress]
    public string? Email { get; set; }

    [DataAnnotations.Url]
    public string? Site { get; set; }

    [DataAnnotations.Range(18, 120)]
    public int Age { get; set; } = 30;

    [DataAnnotations.Range(0d, 1d, MinimumIsExclusive = true)]
    public double Share { get; set; } = 0.5;

    [DataAnnotations.RegularExpression("[0-9]{4}")]
    public string? Pin { get; set; }

    [DataAnnotations.MinLength(1)]
    [DataAnnotations.MaxLength(3)]
    public string[]? Roles { get; set; }

    public string? Password { get; set; }

    [DataAnnotations.Compare(nameof(Password))]
    public string? Confirmation { get; set; }
}

/// <summary>An entity: it doesn't say [Validate], so its System.ComponentModel.DataAnnotations attributes are not rules.</summary>
public sealed class Ledger
{
    [DataAnnotations.Required]
    [DataAnnotations.StringLength(5)]
    public string? Owner { get; set; }
}

/// <summary>An options class: validated when the options are made.</summary>
[Validate]
internal sealed class RetryOptions
{
    [InclusiveBetween(1, 10)]
    public int Attempts { get; set; } = 3;

    [NotEmpty]
    public string? Endpoint { get; set; }
}
