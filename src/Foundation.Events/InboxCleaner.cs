namespace Rocket.Surgery.LaunchPad.Events;

internal sealed class InboxCleaner(string inbox, IInboxStore store, InboxOptions options) : IInboxCleaner
{
    // One statement that deletes a week's events would hold their locks, and its place in the database's log, for as long as it takes.
    private const int BatchSize = 1000;

    public string Inbox => inbox;

    public Task VerifyAsync(CancellationToken cancellationToken) => store.VerifyAsync(cancellationToken);

    public async Task CleanAsync(CancellationToken cancellationToken)
    {
        while (await store.DeleteAsync(options.Retention, BatchSize, cancellationToken).ConfigureAwait(false) >= BatchSize) { }
    }
}
