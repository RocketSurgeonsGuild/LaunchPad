using Microsoft.Azure.Functions.Worker;

namespace Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions;

/// <summary>
///     The function that sends the committed events of every outbox of the application. Azure Functions finds it in this package, so the application
///     declares nothing; its schedule is the application setting <see cref="ScheduleSetting" />, which has to be set.
/// </summary>
/// <remarks>
///     A run sends until nothing is left that can be sent, and gives the lease up. It does nothing while another instance, such as the
///     background service of a web application on the same database, has the lease. An event that can't be sent waits for the next run, and the
///     run ends with a warning that names it; a run fails only when the database does. It deletes the refused events that are too old, too,
///     and counts what is in the outboxes for the metrics, which the background services of other applications do.
/// </remarks>
/// <param name="outboxes">The outboxes of the application.</param>
/// <param name="monitor">Counts what is in them for the metrics. An application without an outbox has none.</param>
[PublicAPI]
public sealed class OutboxTimer(IEnumerable<IOutboxSender> outboxes, IOutboxMonitor? monitor = null)
{
    /// <summary>
    ///     The function's name.
    /// </summary>
    public const string FunctionName = "LaunchPadOutbox";

    /// <summary>
    ///     The application setting that holds the schedule, an NCRONTAB expression such as <c>0 * * * * *</c> for every minute.
    /// </summary>
    public const string ScheduleSetting = "LaunchPadOutboxSchedule";

    /// <summary>
    ///     Sends what waits, and counts what is left.
    /// </summary>
    /// <param name="timer">The timer.</param>
    /// <param name="cancellationToken">Cancelled when the application stops.</param>
    /// <returns>A task that completes when nothing is left that can be sent now, or when the application stops.</returns>
    [Function(FunctionName)]
    public async Task RunAsync([TimerTrigger("%" + ScheduleSetting + "%")] TimerInfo timer, CancellationToken cancellationToken)
    {
        await Task.WhenAll(outboxes.Select(outbox => UntilStopped(outbox.SendAllAsync(cancellationToken), cancellationToken))).ConfigureAwait(false);
        // What is left now.
        if (monitor is { }) await monitor.MeasureAsync(TimerSchedule.Interval(timer), cancellationToken).ConfigureAwait(false);
    }

    // What is left waits for the next run, as an event that can't be sent does, so a run that stops hasn't failed.
    private static async Task UntilStopped(Task run, CancellationToken cancellationToken)
    {
        try
        {
            await run.ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
    }
}
