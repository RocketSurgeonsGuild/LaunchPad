using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Checks every inbox of the application when it starts, and cleans them for as long as it runs, unless
///     <see cref="InboxOptions.CleanInBackground" /> is off.
/// </summary>
internal sealed partial class InboxBackgroundService(
    IEnumerable<IInboxCleaner> cleaners,
    IOptions<InboxOptions> options,
    TimeProvider timeProvider,
    ILogger<InboxBackgroundService> logger
) : BackgroundService
{
    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        // A web application's build starts it to write its documents, where there is no database and no broker.
        if (DocumentBuild.IsRunning) return;

        foreach (var cleaner in cleaners) await cleaner.VerifyAsync(cancellationToken).ConfigureAwait(false);
        if (options.Value.CleanInBackground) await base.StartAsync(cancellationToken).ConfigureAwait(false);
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Task.WhenAll(cleaners.Select(cleaner => CleanAsync(cleaner, stoppingToken)));

    private async Task CleanAsync(IInboxCleaner cleaner, CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var interval = options.Value.CleaningInterval;
            try
            {
                await cleaner.CleanAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            // Nothing depends on it: the events stay for longer than they have to.
            catch (Exception e)
            {
                LogInboxNotCleaned(e, cleaner.Inbox, interval);
            }

            await Task.Delay(interval, timeProvider, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    [LoggerMessage(LogLevel.Warning, "The old events of the inbox of {Inbox} could not be deleted; it is tried again in {Interval}")]
    private partial void LogInboxNotCleaned(Exception exception, string inbox, TimeSpan interval);
}
