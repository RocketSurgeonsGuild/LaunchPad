namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Counts what is in every outbox of the application for its metrics. A background service asks for it again and again. Where that was taken out
///     with <see cref="OutboxRegistrationExtensions.RemoveOutboxBackgroundServices" />, whatever sends the outbox now and then
///     calls it afterwards, such as the timer of an Azure Functions application.
/// </summary>
[PublicAPI]
public interface IOutboxMonitor
{
    /// <summary>
    ///     Counts what is in each outbox now, if something listens to the metrics. An outbox that can't be read has none until it can be, which is
    ///     logged and is no exception.
    /// </summary>
    /// <param name="next">How long until the next call. The metrics say what was counted for three times as long, and then nothing.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when it was counted.</returns>
    Task MeasureAsync(TimeSpan next, CancellationToken cancellationToken);
}
