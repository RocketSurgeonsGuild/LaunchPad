using System.Reflection;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Checks every outbox and inbox of the application when it starts. For as long as it runs it sends the outboxes, unless
///     <see cref="OutboxOptions.SendInBackground" /> is off, and cleans the inboxes, unless <see cref="InboxOptions.CleanInBackground" /> is.
/// </summary>
internal sealed partial class OutboxBackgroundService(
    IEnumerable<IOutboxSender> senders,
    IEnumerable<IInboxCleaner> cleaners,
    IOptions<OutboxOptions> options,
    IOptions<InboxOptions> inboxOptions,
    ILogger<OutboxBackgroundService> logger
) : BackgroundService
{
    // Microsoft.Extensions.ApiDescription.Server starts the application's hosted services when a build writes its OpenAPI documents, where
    // there is no database and no broker, nor the settings of either.
    private static bool WritesDocuments => Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        if (WritesDocuments) return;

        foreach (var sender in senders) await sender.VerifyAsync(cancellationToken).ConfigureAwait(false);
        foreach (var cleaner in cleaners) await cleaner.VerifyAsync(cancellationToken).ConfigureAwait(false);
        if (options.Value.SendInBackground || inboxOptions.Value.CleanInBackground) await base.StartAsync(cancellationToken).ConfigureAwait(false);
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(
            [
                .. options.Value.SendInBackground ? senders.Select(sender => SendAsync(sender, stoppingToken)) : [],
                .. inboxOptions.Value.CleanInBackground ? cleaners.Select(cleaner => CleanAsync(cleaner, stoppingToken)) : [],
            ]
        );

    private async Task SendAsync(IOutboxSender sender, CancellationToken stoppingToken)
    {
        var failures = 0;
        while (!stoppingToken.IsCancellationRequested)
        {
            TimeSpan wait;
            try
            {
                wait = await sender.SendBatchAsync(stoppingToken).ConfigureAwait(false);
                failures = 0;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            // The database can't be reached, or doesn't have the tables yet. The application doesn't stop for it.
            catch (Exception e)
            {
                wait = options.Value.RetryDelay(++failures);
                LogOutboxFailed(e, sender.Outbox, wait);
            }

            if (wait > TimeSpan.Zero) await Task.Delay(wait, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        await sender.ReleaseAsync().ConfigureAwait(false);
    }

    private async Task CleanAsync(IInboxCleaner cleaner, CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var interval = inboxOptions.Value.CleaningInterval;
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

            await Task.Delay(interval, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    [LoggerMessage(LogLevel.Warning, "The old events of the inbox of {Inbox} could not be deleted; it is tried again in {Interval}")]
    private partial void LogInboxNotCleaned(Exception exception, string inbox, TimeSpan interval);

    [LoggerMessage(LogLevel.Error, "The outbox of {Outbox} could not be read or written; it is tried again in {Delay}")]
    private partial void LogOutboxFailed(Exception exception, string outbox, TimeSpan delay);
}
