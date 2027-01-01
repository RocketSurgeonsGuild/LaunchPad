using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Has the <see cref="OutboxMonitor" /> count for as long as the application runs.
/// </summary>
internal sealed class OutboxMonitorService(OutboxMonitor monitor, IOptions<OutboxOptions> options, TimeProvider timeProvider) : BackgroundService
{
    public override Task StartAsync(CancellationToken cancellationToken) =>
        // There is no database when the build starts the application to write its documents.
        DocumentBuild.IsRunning ? Task.CompletedTask : base.StartAsync(cancellationToken);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = options.Value.MeasuringInterval;
        while (!stoppingToken.IsCancellationRequested)
        {
            await monitor.MeasureAsync(interval, stoppingToken).ConfigureAwait(false);
            await Task.Delay(interval, timeProvider, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }
}
