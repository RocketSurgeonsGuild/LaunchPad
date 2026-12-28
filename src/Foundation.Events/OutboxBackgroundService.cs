using System.Reflection;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Checks every outbox of the application when it starts, and sends them for as long as it runs, unless
///     <see cref="OutboxOptions.SendInBackground" /> is off.
/// </summary>
internal sealed partial class OutboxBackgroundService(IEnumerable<IOutboxSender> senders, IOptions<OutboxOptions> options, ILogger<OutboxBackgroundService> logger) : BackgroundService
{
    // Microsoft.Extensions.ApiDescription.Server starts the application's hosted services when a build writes its OpenAPI documents, where
    // there is no database and no broker, nor the settings of either.
    private static bool WritesDocuments => Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        if (WritesDocuments) return;

        foreach (var sender in senders) await sender.VerifyAsync(cancellationToken).ConfigureAwait(false);
        if (options.Value.SendInBackground) await base.StartAsync(cancellationToken).ConfigureAwait(false);
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Task.WhenAll(senders.Select(sender => SendAsync(sender, stoppingToken)));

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

    [LoggerMessage(LogLevel.Error, "The outbox of {Outbox} could not be read or written; it is tried again in {Delay}")]
    private partial void LogOutboxFailed(Exception exception, string outbox, TimeSpan delay);
}
