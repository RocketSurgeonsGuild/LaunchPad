using Rocket.Surgery.LaunchPad.Foundation;

using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Sample.BlazorWasm.Forms;

/// <summary>
///     A launch record as the create and edit forms send it to Sample.Minimal, validated in the browser with the rules Sample.Core's
///     CreateLaunchRecord and EditLaunchRecord requests apply on the server.
/// </summary>
[Validate]
public readonly record struct LaunchRecordRequest
{
    /// <summary>The launch partner.</summary>
    [NotEmpty]
    public string? Partner { get; init; }

    /// <summary>The launch partner's payload.</summary>
    [NotEmpty]
    public string? Payload { get; init; }

    /// <summary>The payload weight.</summary>
    [GreaterThanOrEqualTo(0d)]
    public double PayloadWeightKg { get; init; }

    /// <summary>When the launch is scheduled.</summary>
    public DateTimeOffset ScheduledLaunchDate { get; init; }

    /// <summary>When the launch happened, once it has.</summary>
    public DateTimeOffset? ActualLaunchDate { get; init; }

    /// <summary>
    ///     The version of the launch record the form was filled from, sent as <c>If-Match</c>: a record changed since is not overwritten.
    /// </summary>
    public Guid? Version { get; init; }

    /// <summary>The launch record <paramref name="model" /> describes, to edit.</summary>
    public static LaunchRecordRequest From(LaunchRecordModel model) => new()
    {
        Partner = model.Partner,
        Payload = model.Payload,
        PayloadWeightKg = model.PayloadWeightKg,
        ScheduledLaunchDate = model.ScheduledLaunchDate,
        ActualLaunchDate = model.ActualLaunchDate,
        Version = model.Version,
    };

    /// <summary>The body of the create request of a launch of the rocket <paramref name="rocketId" />.</summary>
    public CreateLaunchRecordRequest ToCreateRequest(Guid rocketId) => new()
    {
        RocketId = rocketId,
        Partner = Partner!,
        Payload = Payload!,
        PayloadWeightKg = PayloadWeightKg,
        ScheduledLaunchDate = ScheduledLaunchDate,
        ActualLaunchDate = ActualLaunchDate,
    };

    /// <summary>The body of the edit request of the launch <paramref name="id" /> of the rocket <paramref name="rocketId" />.</summary>
    public EditLaunchRecordRequest ToEditRequest(Guid id, Guid rocketId) => new()
    {
        Id = id,
        RocketId = rocketId,
        Partner = Partner!,
        Payload = Payload!,
        PayloadWeightKg = PayloadWeightKg,
        ScheduledLaunchDate = ScheduledLaunchDate,
        ActualLaunchDate = ActualLaunchDate,
    };
}

/// <summary>
///     The <see cref="LaunchRecordRequest" /> a Blazor form binds to: a readonly request can't be edited a field at a time.
/// </summary>
[Mutable<LaunchRecordRequest>]
public partial class LaunchRecordForm;
