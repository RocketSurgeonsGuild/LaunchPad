using Rocket.Surgery.LaunchPad.Api;

using Showcase.LaunchSite.Events;
using Showcase.LaunchSite.Received;
using Showcase.LaunchSite.Domain;

namespace Showcase.LaunchSite.Operations;

/// <summary>A launch</summary>
/// <param name="Id">The launch.</param>
/// <param name="Mission">The name of the mission.</param>
/// <param name="Pad">The pad it leaves from.</param>
/// <param name="PlannedFor">When it is to leave.</param>
/// <param name="Status">How far it is.</param>
/// <param name="BoosterId">The booster on the pad, once it has one.</param>
/// <param name="PayloadId">The payload on the booster, once it has one.</param>
/// <param name="CancelReason">Why it was cancelled, if it was.</param>
/// <param name="Revision">Counts the changes of the plan: the entity tag, sent as the <c>ETag</c> header. Send it back as <c>If-Match</c> to change the launch only if nobody else did.</param>
public sealed record LaunchModel(
    LaunchId Id,
    string Mission,
    string Pad,
    DateTimeOffset PlannedFor,
    LaunchStatus Status,
    BoosterId? BoosterId,
    PayloadId? PayloadId,
    string? CancelReason,
    [property: ETag] int Revision
)
{
    internal static LaunchModel From(Launch launch) =>
        new(launch.Id, launch.Mission, launch.Pad, launch.PlannedFor, launch.Status, launch.BoosterId, launch.PayloadId, launch.CancelReason, launch.Revision);
}

/// <summary>A booster at the launch site</summary>
/// <param name="Id">The booster.</param>
/// <param name="SerialNumber">The serial number on its hull.</param>
/// <param name="Engines">How many engines it has.</param>
/// <param name="Status">Where it is.</param>
/// <param name="Flights">How often it has flown and come back.</param>
/// <param name="ArrivedAt">When it reached the launch site.</param>
public sealed record BoosterModel(BoosterId Id, string SerialNumber, int Engines, StockStatus Status, int Flights, DateTimeOffset ArrivedAt);

/// <summary>A payload at the launch site</summary>
/// <param name="Id">The payload.</param>
/// <param name="Name">What it is called.</param>
/// <param name="Kind">What it is.</param>
/// <param name="MassKilograms">Its mass.</param>
/// <param name="Status">Where it is.</param>
/// <param name="ArrivedAt">When it reached the launch site.</param>
public sealed record PayloadModel(PayloadId Id, string Name, PayloadKind Kind, int MassKilograms, StockStatus Status, DateTimeOffset ArrivedAt);

internal static class Paging
{
    public const int DefaultPageSize = 20;

    public const int MaxPageSize = 100;
}
