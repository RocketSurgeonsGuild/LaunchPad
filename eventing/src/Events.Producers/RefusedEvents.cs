namespace Rocket.Surgery.LaunchPad.Events;

internal sealed class RefusedEvents(string outbox, IOutboxStore store) : IRefusedEvents
{
    public string Outbox => outbox;

    public Task<IReadOnlyList<OutboxMessage>> ListAsync(int count, OutboxMessage? after, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        return store.ReadRefusedAsync(count, after, cancellationToken);
    }

    public async Task<bool> ResendAsync(string eventId, CancellationToken cancellationToken)
    {
        // The store takes no ID for all of them.
        ArgumentException.ThrowIfNullOrEmpty(eventId);
        return await store.ResendRefusedAsync(eventId, cancellationToken).ConfigureAwait(false) > 0;
    }

    public Task<int> ResendAllAsync(CancellationToken cancellationToken) => store.ResendRefusedAsync(null, cancellationToken);
}
