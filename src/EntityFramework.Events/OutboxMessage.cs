using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     An event in the outbox: a row that is saved with the application's changes, and deleted once the event is sent.
/// </summary>
/// <remarks>
///     Its table is part of the application's own model and migrations. The attributes below are what the joint and
///     <see cref="EventsModelBuilderExtensions.AddLaunchPadEvents" /> configure, so <c>OnModelCreating</c> can change any of it, such as the
///     table's name.
/// </remarks>
[PublicAPI]
[Table("LaunchPadOutbox")]
public sealed class OutboxMessage
{
    /// <summary>
    ///     The row's key, which the database gives it. Events are sent in this order, which is not a promise: a transaction that commits late has
    ///     a lower number than one that was sent already.
    /// </summary>
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Sequence { get; init; }

    /// <summary>
    ///     The ID of the publish, which every receiver of the event gets.
    /// </summary>
    [MaxLength(64)]
    public required string EventId { get; init; }

    /// <summary>
    ///     The full name of the event host that lists the event.
    /// </summary>
    [MaxLength(512)]
    public required string EventHost { get; init; }

    /// <summary>
    ///     The event's name on the wire.
    /// </summary>
    [MaxLength(512)]
    public required string EventName { get; init; }

    /// <summary>
    ///     When the event was published, in UTC, by the clock of the instance that published it. Nothing is decided by it.
    /// </summary>
    public required DateTimeOffset Time { get; init; }

    /// <summary>
    ///     The W3C <c>traceparent</c> of the publish, or null when it was part of no trace.
    /// </summary>
    [MaxLength(128)]
    public string? TraceParent { get; init; }

    /// <summary>
    ///     The W3C <c>tracestate</c> that goes with <see cref="TraceParent" />, or null.
    /// </summary>
    public string? TraceState { get; init; }

    /// <summary>
    ///     The event as JSON, in UTF-8.
    /// </summary>
    [SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = "Entity Framework Core maps a byte array to a column.")]
    public required byte[] Content { get; init; }

    /// <summary>
    ///     When the broker refused the event itself, by the database's clock, or null. A refused event stays in the table and is not sent again
    ///     until this is set back to null.
    /// </summary>
    public DateTimeOffset? RefusedAt { get; init; }

    /// <summary>
    ///     Why the broker refused the event, or null.
    /// </summary>
    public string? RefusedReason { get; init; }
}
