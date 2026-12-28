using Microsoft.EntityFrameworkCore;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>What sends one event of one event host whose outbox is in <typeparamref name="TContext" />.</summary>
internal sealed record OutboxRoute<TContext>(string EventHost, string EventName, Func<IServiceProvider, IEventSender> Sender)
    where TContext : DbContext;
