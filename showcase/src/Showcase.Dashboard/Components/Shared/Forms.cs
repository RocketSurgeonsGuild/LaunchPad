using Rocket.Surgery.LaunchPad.Validation.Rules;

using PayloadKind = Factory.PayloadKind;

namespace Showcase.Dashboard.Components.Shared;

// The forms of the dashboard, validated by LaunchPad in the browser's session (<LaunchPadValidator />) with the same rules the services
// have for their requests. A service validates what it is sent whatever the form did: these only spare the user a round trip.

/// <summary>An order for a booster.</summary>
[Validate]
public sealed partial class BoosterOrderForm
{
    /// <summary>How many engines it gets.</summary>
    [InclusiveBetween(1, 9)]
    public int Engines { get; set; } = 9;
}

/// <summary>An order for a payload.</summary>
[Validate]
public sealed partial class PayloadOrderForm
{
    /// <summary>What it is called.</summary>
    [NotEmpty, MaxLength(100)]
    public string Name { get; set; } = "";

    /// <summary>What it is.</summary>
    [IsInEnum]
    public PayloadKind Kind { get; set; } = PayloadKind.Satellite;

    /// <summary>What it weighs.</summary>
    [InclusiveBetween(1, 20_000)]
    public int MassKilograms { get; set; } = 500;
}

/// <summary>A launch to plan, or a planned one to change.</summary>
[Validate]
public sealed partial class LaunchForm
{
    /// <summary>The pads the launch site has.</summary>
    public static IReadOnlyList<string> Pads { get; } = ["39A", "40", "4E"];

    /// <summary>What the launch is called.</summary>
    [NotEmpty, MaxLength(100)]
    public string Mission { get; set; } = "";

    /// <summary>The pad it leaves from.</summary>
    [NotEmpty]
    public string Pad { get; set; } = Pads[0];

    /// <summary>When it leaves, on the server's clock: the input the browser shows has no time zone.</summary>
    public DateTimeOffset PlannedFor { get; set; }
}

/// <summary>Why a launch is cancelled or a flight aborted.</summary>
[Validate]
public sealed partial class ReasonForm
{
    /// <summary>The reason, which the mission log keeps.</summary>
    [NotEmpty, MaxLength(200)]
    public string Reason { get; set; } = "";
}
