namespace Rocket.Surgery.LaunchPad.Events;

internal sealed class InboxCleaner(string inbox, IInboxStore store, InboxOptions options) : IInboxCleaner
{
    // One transaction that deletes a week's events would hold their locks, and its place in the database's log, for as long as it takes. One for
    // each event would have the database write its log to the disk each time.
    private const int BatchSize = 100;

    public string Inbox => inbox;

    public Task VerifyAsync(CancellationToken cancellationToken) => store.VerifyAsync(cancellationToken);

    public async Task CleanAsync(CancellationToken cancellationToken)
    {
        while (await store.DeleteAsync(options.Retention, BatchSize, cancellationToken).ConfigureAwait(false) >= BatchSize) { }
    }
}
