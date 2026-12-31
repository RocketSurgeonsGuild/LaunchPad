namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     What waits for the changes one event was published with: the hosts that push the event to connected clients, which can't take a push
///     back. Whoever saves those changes says when they are committed, with <see cref="Committed" />. When they are rolled back or never
///     saved it says nothing, and nothing is pushed.
/// </summary>
[PublicAPI]
public sealed class EventCommit
{
    private readonly EventPushes _pushes;
    private int _committed;

    internal EventCommit(EventPushes pushes) => _pushes = pushes;

    /// <summary>
    ///     The ID of the publish, for a log.
    /// </summary>
    public string EventId => _pushes.EventId;

    /// <summary>
    ///     The type the event was published as, for a log.
    /// </summary>
    public Type EventType => _pushes.EventType;

    /// <summary>
    ///     Says that the changes are committed, which has every event host push the event in the background. Only the first call does anything,
    ///     so a commit that is reported twice pushes once.
    /// </summary>
    /// <remarks>
    ///     It doesn't wait for a push and never throws, as the commit can't be undone, so it can be called with a database connection open. A push
    ///     that fails is logged, and marks the span of its event host as failed; so does one that takes longer than ten seconds. For the events of
    ///     one transaction call it in the order they were published, which is the order each host pushes them in.
    /// </remarks>
    public void Committed()
    {
        if (Interlocked.Exchange(ref _committed, 1) == 0 && _pushes.Release()) _pushes.Push();
    }
}

/// <summary>
///     The pushes of one publish, and how many commits they still wait for. The publish itself counts as one until it is over.
/// </summary>
internal sealed class EventPushes(Type eventType, string eventId, Action push)
{
    private int _waitingFor = 1;

    public Type EventType => eventType;

    public string EventId => eventId;

    public EventCommit WaitForCommit()
    {
        Interlocked.Increment(ref _waitingFor);
        return new(this);
    }

    /// <summary>One commit less to wait for.</summary>
    /// <returns>Whether nothing is left to wait for.</returns>
    public bool Release() => Interlocked.Decrement(ref _waitingFor) == 0;

    /// <summary>Puts them in the queues of their event hosts.</summary>
    public void Push() => push();
}
