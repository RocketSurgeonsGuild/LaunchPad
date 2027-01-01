namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Something that happened, which an application publishes and its event hosts send.
/// </summary>
/// <remarks>
///     A type gets it from <c>[Event]</c>: LaunchPad's analyzer writes it into a part of the type, so the type and those it is nested in are
///     <c>partial</c>. A type that implements <see cref="EventName" /> itself keeps what it says, which has to be the name <c>[Event]</c> gives it.
/// </remarks>
[PublicAPI]
public interface IEvent
{
    /// <summary>
    ///     The event's name on every transport: the <c>Name</c> of its <c>[Event]</c>, or the type's name with the names of the types it is nested in
    ///     before it.
    /// </summary>
    abstract static string EventName { get; }
}
