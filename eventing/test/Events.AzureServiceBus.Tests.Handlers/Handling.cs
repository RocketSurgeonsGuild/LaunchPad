using System.Collections.Concurrent;
using System.Diagnostics;
using Events.Producers.ServerSentEvents.Tests.Contracts;
using Rocket.Surgery.LaunchPad.Events;

namespace Events.AzureServiceBus.Tests.Handlers;

/// <summary>One time a handler ran: the message as LaunchPad handed it over, the event, and the span that was current.</summary>
public sealed record Handled(IReceivedEvent Message, object Event, Activity? Activity);

/// <summary>What the handlers of the application did, and what a test has them answer.</summary>
public sealed class Handling
{
    private readonly SemaphoreSlim _handled = new(0);

    public ConcurrentQueue<Handled> All { get; } = [];

    /// <summary>What a handler answers; it is done unless the test says otherwise.</summary>
    public Func<Handled, CancellationToken, Task<Outcome>> Answer { get; set; } = (_, _) => Task.FromResult<Outcome>(new Done());

    public async ValueTask<Outcome> Handle(IReceivedEvent message, object received, CancellationToken cancellationToken)
    {
        var handled = new Handled(message, received, Activity.Current);
        All.Enqueue(handled);
        _handled.Release();
        return await Answer(handled, cancellationToken);
    }

    /// <summary>Waits until a handler has started.</summary>
    public async Task<Handled> Next(int seconds = 30)
    {
        return !await _handled.WaitAsync(TimeSpan.FromSeconds(seconds))
            ? throw new TimeoutException($"No event was handled; {All.Count} were before.")
            : All.Last();
    }
}

/// <summary>An event with no rules, whose handler is not in the application's own project.</summary>
public static partial class OnCountdownHeld
{
    public sealed record Message(CountdownHeld Event) : Received<CountdownHeld>(Event);

    private static ValueTask<Outcome> Handle(Message message, Handling handling, CancellationToken cancellationToken) => handling.Handle(message, message.Event, cancellationToken);
}
