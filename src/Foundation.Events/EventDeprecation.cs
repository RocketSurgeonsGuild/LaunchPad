using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Says that an event is deprecated: its type is <c>[Obsolete]</c>, and may have a <see cref="DeprecatedAttribute" /> with its dates.
/// </summary>
[PublicAPI]
public sealed record EventDeprecation
{
    /// <summary>
    ///     The message of the <c>[Obsolete]</c>.
    /// </summary>
    public string? Message { get; init; }

    /// <summary>
    ///     The day the event is deprecated from, <c>yyyy-MM-dd</c>, at midnight UTC.
    /// </summary>
    public string? Date { get; init; }

    /// <summary>
    ///     The day the event is no longer sent, <c>yyyy-MM-dd</c>, at midnight UTC.
    /// </summary>
    public string? Sunset { get; init; }

    /// <summary>
    ///     Where a reader learns about the deprecation and what replaces the event.
    /// </summary>
    public string? Link { get; init; }
}
