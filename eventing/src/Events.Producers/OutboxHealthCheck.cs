using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Reports an outbox that falls behind, by <see cref="OutboxHealthOptions" />.
/// </summary>
internal sealed class OutboxHealthCheck(string outbox, OutboxMonitor monitor, IOptions<OutboxHealthOptions> options, TimeProvider timeProvider) : IHealthCheck
{
    /// <summary>The name of the health check of an outbox.</summary>
    public static string NameOf(string outbox) => $"outbox:{outbox}";

    // Less than the second Kubernetes gives a probe, as one without an answer is as good as one that fails.
    private static readonly TimeSpan _timeout = TimeSpan.FromMilliseconds(800);

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var limits = options.Value;
        OutboxBacklog backlog;
        try
        {
            // A driver can be slow to give up, so it isn't waited for. A later probe has what a slow database answers after all.
            backlog = await monitor.MeasureAsync(outbox, CancellationToken.None).WaitAsync(_timeout, timeProvider, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Without the exception, which can name the server and the user of the database: a report can be open to everybody. The monitor logs it.
            return new(context.Registration.FailureStatus, "The outbox could not be read.");
        }

        var age = backlog.OldestAge(timeProvider.GetUtcNow());
        var data = new Dictionary<string, object> { ["waiting"] = backlog.Waiting, ["refused"] = backlog.Refused };
        if (age is { } known) data["oldestAge"] = known;

        return age > limits.MaxAge ? new(context.Registration.FailureStatus, $"The event that is first in line has waited for {age}, longer than {limits.MaxAge}.", data: data)
            : backlog.Waiting > limits.MaxWaiting ? new(context.Registration.FailureStatus, $"{backlog.Waiting} events wait to be sent, more than {limits.MaxWaiting}.", data: data)
            : HealthCheckResult.Healthy(data: data);
    }
}
