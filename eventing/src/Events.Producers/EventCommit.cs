namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     What waits for the changes one event was published with: the hosts that push the event to connected clients, which can't take a push
///     back. Whoever saves those changes says when they are committed, with <see cref="CommittedAsync" />. When they are rolled back or never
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
    ///     Says that the changes are committed, which pushes the event. Only the first call does anything, so a commit that is reported twice
    ///     pushes once.
    /// </summary>
    /// <remarks>
    ///     It never throws, as the commit can't be undone: a push that fails is logged, and marks the span of its event host as failed. It takes
    ///     no cancellation token for the same reason, but gives up on a push that takes longer than ten seconds. For the events of one
    ///     transaction use <see cref="AllCommittedAsync" />.
    /// </remarks>
    /// <returns>A task that completes when every host has pushed the event, or was given up.</returns>
    public ValueTask CommittedAsync() => PushAsync(CancellationToken.None);

    /// <summary>
    ///     Says that the changes of several events are committed, as <see cref="CommittedAsync" /> does for one. They are pushed one after the
    ///     other, and what isn't pushed ten seconds later is given up, so that a commit with many events doesn't wait longer than one with a
    ///     single event.
    /// </summary>
    /// <param name="commits">The events of a transaction, in the order they were published.</param>
    /// <returns>A task that completes when every host has pushed the events, or was given up.</returns>
    public static async ValueTask AllCommittedAsync(IEnumerable<EventCommit> commits)
    {
        ArgumentNullException.ThrowIfNull(commits);
        EventCommit[] all = [.. commits];
        if (all is []) return;
        using var limit = new CancellationTokenSource(EventPublisher.PushTimeout, all[0]._pushes.TimeProvider);
        foreach (var commit in all) await commit.PushAsync(limit.Token).ConfigureAwait(false);
    }

    private ValueTask PushAsync(CancellationToken giveUp) =>
        Interlocked.Exchange(ref _committed, 1) == 0 && _pushes.Release() ? _pushes.PushAsync(giveUp) : ValueTask.CompletedTask;
}

/// <summary>
///     The pushes of one publish, and how many commits they still wait for. The publish itself counts as one until it is over.
/// </summary>
internal sealed class EventPushes(Type eventType, string eventId, TimeProvider timeProvider, Func<CancellationToken, ValueTask> push)
{
    private int _waitingFor = 1;

    public Type EventType => eventType;

    public string EventId => eventId;

    /// <summary>The clock the pushes are given up by.</summary>
    public TimeProvider TimeProvider => timeProvider;

    public EventCommit WaitForCommit()
    {
        Interlocked.Increment(ref _waitingFor);
        return new(this);
    }

    /// <summary>One commit less to wait for.</summary>
    /// <returns>Whether nothing is left to wait for.</returns>
    public bool Release() => Interlocked.Decrement(ref _waitingFor) == 0;

    public ValueTask PushAsync(CancellationToken giveUp) => push(giveUp);
}
