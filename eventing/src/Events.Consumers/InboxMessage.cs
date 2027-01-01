using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     An event in an inbox: a subscription's delivery of it was handled. It is saved with the changes of the handler, and deleted when it is
///     older than <see cref="InboxOptions.Retention" />.
/// </summary>
/// <remarks>
///     It says nothing about where it is saved, as an <c>OutboxMessage</c> doesn't.
/// </remarks>
[PublicAPI]
public sealed class InboxMessage
{
    /// <summary>
    ///     What identifies the event, of which there is one row: the SHA-256 hash of <see cref="Subscription" />, <see cref="EventName" />,
    ///     <see cref="Source" /> and <see cref="EventId" />.
    /// </summary>
    /// <remarks>
    ///     An ID is unique for one source only, and one the broker gave for one subscription of one event. Other services decide how long an ID and
    ///     a source are, which can be more than a database's index takes, and a database can compare text without regard to case. A hash has
    ///     neither problem, and tells a source that is missing from an empty one.
    /// </remarks>
#pragma warning disable CA1819 // The key of a row
    public required byte[] Key { get; init; }
#pragma warning restore CA1819

    /// <summary>
    ///     The subscription the event was received from.
    /// </summary>
    public required string Subscription { get; init; }

    /// <summary>
    ///     The event's name on the wire.
    /// </summary>
    public required string EventName { get; init; }

    /// <summary>
    ///     Which application published the event, or null when the message didn't say.
    /// </summary>
    public string? Source { get; init; }

    /// <summary>
    ///     The ID of the event's publish.
    /// </summary>
    public required string EventId { get; init; }

    /// <summary>
    ///     When its handler began, in UTC, by the clock of the instance that ran it. Only the retention depends on it, so that has to be far longer than their clocks can differ.
    /// </summary>
    public required DateTimeOffset HandledAt { get; init; }

    /// <summary>
    ///     Makes the message of an event.
    /// </summary>
    /// <param name="subscription">The subscription the event was received from.</param>
    /// <param name="eventName">The event's name on the wire.</param>
    /// <param name="source">Which application published the event, or null when the message doesn't say.</param>
    /// <param name="eventId">The ID of the event's publish.</param>
    /// <param name="handledAt">When its handler begins, which is now, by the application's <see cref="TimeProvider" />.</param>
    /// <returns>The message.</returns>
    public static InboxMessage Create(string subscription, string eventName, string? source, string eventId, DateTimeOffset handledAt)
    {
        ArgumentException.ThrowIfNullOrEmpty(subscription);
        ArgumentException.ThrowIfNullOrEmpty(eventName);
        ArgumentException.ThrowIfNullOrEmpty(eventId);

        return new()
        {
            Key = Hash(subscription, eventName, source, eventId),
            Subscription = subscription,
            EventName = eventName,
            Source = Storable(source),
            EventId = Storable(eventId),
            HandledAt = handledAt.ToUniversalTime(),
        };
    }

    // Each part has its length before it, so that no two lists of parts are the same bytes.
    private static byte[] Hash(params ReadOnlySpan<string?> parts)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> length = stackalloc byte[sizeof(int)];
        foreach (var part in parts)
        {
            var bytes = part is null ? [] : Encoding.UTF8.GetBytes(part);
            BinaryPrimitives.WriteInt32LittleEndian(length, part is null ? -1 : bytes.Length);
            hash.AppendData(length);
            hash.AppendData(bytes);
        }

        return hash.GetHashAndReset();
    }

    // PostgreSQL has no text with a NUL in it, and an event must not fail for what is only there to be read.
    [return: NotNullIfNotNull(nameof(text))]
    private static string? Storable(string? text) => text?.Replace('\0', '\uFFFD');
}
