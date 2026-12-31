using System.Collections.Concurrent;
using System.Diagnostics;
using Events.AzureServiceBus.Tests.Handlers;
using Events.Producers.ServerSentEvents.Tests.Contracts;
using Keryx;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

namespace Events.AzureServiceBus.Tests;

/// <summary>
///     What the application hears from other services: two of the events it sends itself, one of them handled in a library. Its inbox is that of
///     the application's DbContext.
/// </summary>
[EventHost(EventTransport.AzureServiceBus, Subscription = "launch-control", DbContext = typeof(LaunchContext))]
[Receives<RocketLaunched>]
[Receives<CountdownHeld>]
public static partial class LaunchReceipts;

/// <summary>The rules of an event of another assembly: those of the application that receives it.</summary>
public static partial class OnRocketLaunched
{
    public sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event);

    private static void Validate(IValidationBuilder<RocketLaunched> v) => v.Ensure(x => x.Pad).NotEmpty();

    // It sends a request, and that publishes an event: both are a part of the trace the received event is in.
    private static async ValueTask<Outcome> Handle(Message message, Handling handling, Holds holds, LaunchContext context, ISender sender, CancellationToken cancellationToken)
    {
        holds.Handlers.Enqueue(context);
        if (message.Event.Window is LaunchWindow.Backup) await sender.Send(new HoldCountdown.Request(message.Event.Pad), cancellationToken);
        return await handling.Handle(message, message.Event, cancellationToken);
    }
}

public static partial class HoldCountdown
{
    public sealed record Request(string Pad) : IRequest;

    private static async ValueTask Handle(Request request, Holds holds, IEventPublisher publisher, LaunchContext context, CancellationToken cancellationToken)
    {
        holds.Requests.Enqueue(Activity.Current);
        // An endpoint can send this request too. The handler of a received event is in the inbox's transaction, which that commits.
        await using var transaction = context.Database.CurrentTransaction is null ? await context.Database.BeginTransactionAsync(cancellationToken) : null;
        await publisher.PublishAsync(new CountdownHeld($"{request.Pad} is in use"), cancellationToken: cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        await holds.BeforeCommit();
        if (transaction is { }) await transaction.CommitAsync(cancellationToken);
    }
}

/// <summary>What the handlers got, and what a test has them wait for.</summary>
public sealed class Holds
{
    public ConcurrentQueue<LaunchContext> Handlers { get; } = [];

    public ConcurrentQueue<Activity?> Requests { get; } = [];

    /// <summary>What happens between a handler's save, with the event it publishes, and the commit.</summary>
    public Func<Task> BeforeCommit { get; set; } = () => Task.CompletedTask;
}
