using NodaTime;
using Riok.Mapperly.Abstractions;
using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Primitives;
using Sample.Core.Domain;

namespace Sample.Core.Models;

/// <summary>
///     Unique Id of a launch record
/// </summary>
// The empty ID is read like any other, as the samples' clients send it in the bodies whose ID the route gives: the operations' validators
// reject it (IsAssigned).
[StrongId<Guid>(RejectEmpty = false)]
public readonly partial record struct LaunchRecordId;

/// <summary>
///     The launch record details
/// </summary>
public partial record LaunchRecordModel
{
    /// <summary>
    ///     The launch record id
    /// </summary>
    public LaunchRecordId Id { get; init; }

    /// <summary>
    ///     The launch partner
    /// </summary>
    public string Partner { get; init; } = null!;

    /// <summary>
    ///     The payload details
    /// </summary>
    public string Payload { get; init; } = null!;

    /// <summary>
    ///     The payload weight in Kg
    /// </summary>
    public long PayloadWeightKg { get; init; }

    /// <summary>
    ///     The actual launch date
    /// </summary>
    /// <remarks>
    ///     Will be updated when the launch happens
    /// </remarks>
    public OffsetDateTime? ActualLaunchDate { get; init; }

    /// <summary>
    ///     The intended date for the launch
    /// </summary>
    public OffsetDateTime ScheduledLaunchDate { get; init; }

    /// <summary>
    ///     The serial number of the reusable rocket
    /// </summary>
    public string RocketSerialNumber { get; init; } = null!;

    /// <summary>
    ///     The kind of rocket that will be launching
    /// </summary>
    public RocketType RocketType { get; init; }

    /// <summary>
    ///     The version of the launch record this model was read at, new every time the record is saved: its entity tag, sent as the
    ///     <c>ETag</c> header over HTTP. Send it back as <c>If-Match</c> to change the record only if nobody changed it since.
    /// </summary>
    [ETag]
    public Guid Version { get; init; }
}

internal static partial class ModelMapper
{
    [MapperIgnoreSource(nameof(LaunchRecord.RocketId))]
    public static partial LaunchRecordModel Map(LaunchRecord launchRecord);

    public static partial IQueryable<LaunchRecordModel> ProjectTo(IQueryable<LaunchRecord> rocket);
}
