using Microsoft.EntityFrameworkCore;

namespace Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

/// <summary>
///     Keeps the events one event host sends, in the scope's DbContext.
/// </summary>
/// <remarks>
///     A publisher has every outbox of the application, so this one has its DbContext made only when it keeps an event: publishing makes no other
///     context, and something a context is configured with, such as an interceptor, can have a publisher itself.
/// </remarks>
internal sealed class Outbox<TContext>(Lazy<OutboxChanges<TContext>> changes, EventHostMetadata host) : IEventOutbox
    where TContext : DbContext
{
    public bool CanSend<TEvent>()
        where TEvent : IEvent => host.Sends<TEvent>();

    public ValueTask AddAsync<TEvent>(PublishedEvent<TEvent> published, CancellationToken cancellationToken)
        where TEvent : IEvent
    {
        changes.Value.Add(published, host.FullName);
        return ValueTask.CompletedTask;
    }
}
