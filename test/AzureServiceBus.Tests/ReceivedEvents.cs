using System.Collections.Concurrent;
using System.Diagnostics;

using AzureServiceBus.Tests.Handlers;

using Keryx;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using ServerSentEvents.Tests.Contracts;

namespace AzureServiceBus.Tests;

/// <summary>What the application hears from other services: two of the events it sends itself, one of them handled in a library.</summary>
[EventHost(EventTransport.AzureServiceBus, Subscription = "launch-control")]
[Receives<RocketLaunched>]
[Receives<CountdownHeld>]
public static partial class LaunchReceipts;

/// <summary>The rules of an event of another assembly: those of the application that receives it.</summary>
public static partial class OnRocketLaunched
{
    public sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event);

    private static void Validate(IValidationBuilder<RocketLaunched> v) => v.Ensure(x => x.Pad).NotEmpty();

    // It sends a request, and that publishes an event: both are a part of the trace the received event is in.
    private static async ValueTask<Outcome> Handle(Message message, Handling handling, Inbox inbox, LaunchContext context, ISender sender, CancellationToken cancellationToken)
    {
        inbox.Handlers.Enqueue(context);
        if (message.Event.Window is LaunchWindow.Backup) await sender.Send(new HoldCountdown.Request(message.Event.Pad), cancellationToken);
        return await handling.Handle(message, message.Event, cancellationToken);
    }
}

public static partial class HoldCountdown
{
    public sealed record Request(string Pad) : IRequest;

    private static async ValueTask Handle(Request request, Inbox inbox, IEventPublisher publisher, LaunchContext context, CancellationToken cancellationToken)
    {
        inbox.Requests.Enqueue(Activity.Current);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await publisher.PublishAsync(new CountdownHeld($"{request.Pad} is in use"), cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        await inbox.BeforeCommit();
        await transaction.CommitAsync(cancellationToken);
    }
}

/// <summary>What the behavior of an inbox needs: the event's ID, before the handler runs, and the DbContext the handler gets.</summary>
public sealed class Inbox
{
    public ConcurrentQueue<(string Id, LaunchContext Context)> Seen { get; } = [];

    public ConcurrentQueue<LaunchContext> Handlers { get; } = [];

    public ConcurrentQueue<Activity?> Requests { get; } = [];

    /// <summary>What happens between a handler's save, with the event it publishes, and its commit.</summary>
    public Func<Task> BeforeCommit { get; set; } = () => Task.CompletedTask;
}

[RequestBehavior, GlobalBehavior, BehaviorOrder(Phase.Caching)]
internal static partial class InboxBehavior
{
    public static ValueTask<TResponse> Handle<TRequest, TResponse, TNext>(TRequest request, TNext next, Inbox inbox, LaunchContext context, CancellationToken cancellationToken)
        where TRequest : IRequest<TResponse>, IReceivedEvent
        where TNext : struct, INext<TResponse>
    {
        inbox.Seen.Enqueue((request.Id, context));
        return next.InvokeAsync(cancellationToken);
    }
}
