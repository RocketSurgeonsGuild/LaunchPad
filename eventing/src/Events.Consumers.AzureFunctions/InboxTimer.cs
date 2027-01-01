using Microsoft.Azure.Functions.Worker;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions;

/// <summary>
///     The function that deletes old events from every inbox of the application. Azure Functions finds it in this package, so the application
///     declares nothing; its schedule is the application setting <see cref="ScheduleSetting" />, which has to be set.
/// </summary>
/// <remarks>
///     A run deletes the events that were handled longer ago than <see cref="InboxOptions.Retention" />. Another instance that does the same at
///     once, such as the background service of a web application on the same database, does no harm. A run fails only when the database does. It
///     counts what is in the inboxes for the metrics, too.
/// </remarks>
/// <param name="inboxes">The inboxes of the application.</param>
/// <param name="monitor">Counts what is in them for the metrics. An application without an inbox has none.</param>
[PublicAPI]
public sealed class InboxTimer(IEnumerable<IInboxCleaner> inboxes, IInboxMonitor? monitor = null)
{
    /// <summary>
    ///     The function's name.
    /// </summary>
    public const string FunctionName = "LaunchPadInbox";

    /// <summary>
    ///     The application setting that holds the schedule, an NCRONTAB expression such as <c>0 0 * * * *</c> for every hour.
    /// </summary>
    public const string ScheduleSetting = "LaunchPadInboxSchedule";

    /// <summary>
    ///     Cleans the inboxes, and counts what is left.
    /// </summary>
    /// <param name="timer">The timer.</param>
    /// <param name="cancellationToken">Cancelled when the application stops.</param>
    /// <returns>A task that completes when no event is left that is too old, or when the application stops.</returns>
    [Function(FunctionName)]
    public async Task RunAsync([TimerTrigger("%" + ScheduleSetting + "%")] TimerInfo timer, CancellationToken cancellationToken)
    {
        await Task.WhenAll(inboxes.Select(inbox => UntilStopped(inbox.CleanAsync(cancellationToken), cancellationToken))).ConfigureAwait(false);
        // What is left now.
        if (monitor is { }) await monitor.MeasureAsync(TimerSchedule.Interval(timer), cancellationToken).ConfigureAwait(false);
    }

    // What is left is deleted by the next run, so a run that stops hasn't failed.
    private static async Task UntilStopped(Task run, CancellationToken cancellationToken)
    {
        try
        {
            await run.ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
    }
}
