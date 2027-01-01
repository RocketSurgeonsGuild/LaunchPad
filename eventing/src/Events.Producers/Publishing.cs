using System.Diagnostics;
using System.Runtime.ExceptionServices;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>What publishing and pushing an event have in common.</summary>
internal static class Publishing
{
    /// <summary>Gives an event its ID, its time and its trace, and hands it over in a span of its own, named after the operation.</summary>
    public static async ValueTask RunAsync<TEvent>(
        string operation,
        TEvent @event,
        EventPublishOptions? options,
        TimeProvider timeProvider,
        Func<PublishedEvent<TEvent>, CancellationToken, ValueTask> send,
        CancellationToken cancellationToken
    )
        where TEvent : IEvent
    {
        ArgumentNullException.ThrowIfNull(@event);
        cancellationToken.ThrowIfCancellationRequested();

        var now = timeProvider.GetUtcNow();
        var id = Guid.CreateVersion7(now).ToString();
        using var activity = SendingInstrumentation.StartPublish(operation, typeof(TEvent), id);
        // The caller's trace when nothing listens to events, so the event still carries one.
        var trace = ( activity ?? Activity.Current ) is { IdFormat: ActivityIdFormat.W3C } current ? current : null;
        try
        {
            await send(new() { Id = id, Time = now, TraceParent = trace?.Id, TraceState = trace?.TraceStateString, Options = options, Event = @event }, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception e)
        {
            EventsInstrumentation.Fail(activity, e);
            throw;
        }
    }

    /// <summary>Hands something over to every event host. One that fails doesn't keep it from the others.</summary>
    /// <exception cref="AggregateException">Several failed. The exception of a single one is thrown as it is.</exception>
    public static async ValueTask ForEachAsync<THost>(IReadOnlyList<THost> hosts, Func<THost, ValueTask> send, CancellationToken cancellationToken)
    {
        List<Exception> failures = [];
        foreach (var host in hosts)
        {
            try
            {
                await send(host).ConfigureAwait(false);
            }
            catch (Exception e) when (e is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                failures.Add(e);
            }
        }

        if (failures is [var only]) ExceptionDispatchInfo.Throw(only);
        if (failures is not []) throw new AggregateException($"{failures.Count} event hosts could not take the event.", failures);
    }
}
