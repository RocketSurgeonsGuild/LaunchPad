using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     An event in an outbox: it is saved with the application's changes, and deleted once the event is sent.
/// </summary>
/// <remarks>
///     It says nothing about where it is saved. An <see cref="IOutboxStore" /> decides that, and can return a type derived from this one to know
///     again where a message came from, such as the document that holds it.
/// </remarks>
[PublicAPI]
public class OutboxMessage
{
    /// <summary>
    ///     The message's place in its outbox, where the store gives it one. Events are sent in this order, which is not a promise: a transaction
    ///     that commits late has a lower number than one that was sent already.
    /// </summary>
    public long Sequence { get; init; }

    /// <summary>
    ///     The ID of the publish, which every receiver of the event gets. Two event hosts that list the same event have a message each, with the
    ///     same ID.
    /// </summary>
    public required string EventId { get; init; }

    /// <summary>
    ///     The full name of the event host that lists the event.
    /// </summary>
    public required string EventHost { get; init; }

    /// <summary>
    ///     The event's name on the wire.
    /// </summary>
    public required string EventName { get; init; }

    /// <summary>
    ///     When the event was published, in UTC, by the clock of the instance that published it. It decides only when an event that can't be sent is
    ///     reported (<see cref="OutboxOptions.ReportAge" />).
    /// </summary>
    public required DateTimeOffset Time { get; init; }

    /// <summary>
    ///     The W3C <c>traceparent</c> of the publish, or null when it was part of no trace.
    /// </summary>
    public string? TraceParent { get; init; }

    /// <summary>
    ///     The W3C <c>tracestate</c> that goes with <see cref="TraceParent" />, or null.
    /// </summary>
    public string? TraceState { get; init; }

    /// <summary>
    ///     The event as JSON, in UTF-8.
    /// </summary>
    [SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = "A store saves it as it is; Entity Framework Core maps a byte array to a column.")]
    public required byte[] Content { get; init; }

    /// <summary>
    ///     How often the event could not be sent. Of the events of one name that wait for each other, only the first one's attempts count.
    /// </summary>
    public int Attempts { get; init; }

    /// <summary>
    ///     When it was logged as an error that the event can't be sent, by the store's clock, or null. It is logged once. In UTC.
    /// </summary>
    public DateTimeOffset? ReportedAt { get; init; }

    /// <summary>
    ///     When the broker refused the event itself, by the store's clock, or null. A refused event stays in the outbox and is only sent again when
    ///     the application says so (<see cref="IRefusedEvents" />). In UTC.
    /// </summary>
    public DateTimeOffset? RefusedAt { get; init; }

    /// <summary>
    ///     Why the broker refused the event, or null.
    /// </summary>
    public string? RefusedReason { get; init; }

    /// <summary>
    ///     Makes the message of a published event, with the event written as JSON. An <see cref="IEventOutbox" /> calls it.
    /// </summary>
    /// <param name="published">The event, with the ID, time and trace of its publish.</param>
    /// <param name="eventHost">The full name of the event host that lists the event.</param>
    /// <param name="eventName">The event's name on the wire.</param>
    /// <param name="json">The application's JSON options, which have to have a context that declares the event.</param>
    /// <typeparam name="TEvent">The event's type.</typeparam>
    /// <returns>The message.</returns>
    /// <exception cref="NotSupportedException">No JSON context has metadata for the event.</exception>
    public static OutboxMessage Create<TEvent>(PublishedEvent<TEvent> published, string eventHost, string eventName, JsonSerializerOptions json)
        where TEvent : notnull
    {
        ArgumentNullException.ThrowIfNull(published);
        ArgumentException.ThrowIfNullOrEmpty(eventHost);
        ArgumentException.ThrowIfNullOrEmpty(eventName);
        ArgumentNullException.ThrowIfNull(json);

        // An event published over server-sent events alone can have its context in ASP.NET Core's HTTP JSON options, which a worker doesn't have.
        return !json.TryGetTypeInfo(typeof(TEvent), out var typeInfo)
            ? throw new NotSupportedException(
                $"No JSON context registered in the application's services has metadata for {typeof(TEvent)}; add [JsonSerializable(typeof({typeof(TEvent).Name}))] to a context and register it with services.AddJsonTypeInfoResolver(...). The HTTP JSON options are not used for the outbox."
            )
            : new()
            {
                EventId = published.Id,
                EventHost = eventHost,
                EventName = eventName,
                Time = published.Time.ToUniversalTime(),
                TraceParent = published.TraceParent,
                TraceState = published.TraceState,
                Content = JsonSerializer.SerializeToUtf8Bytes(published.Event, (JsonTypeInfo<TEvent>)typeInfo),
            };
    }
}
