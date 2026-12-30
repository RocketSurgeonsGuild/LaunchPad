namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Which way an event goes, as the application that lists it sees it.
/// </summary>
[PublicAPI]
public enum EventDirection
{
    /// <summary>
    ///     The application sends it.
    /// </summary>
    Send,

    /// <summary>
    ///     The application receives it.
    /// </summary>
    Receive,
}
