using System.Collections.Concurrent;
using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;
using Rocket.Surgery.LaunchPad.Tests;

#pragma warning disable CA2025 // Every task that uses a host is awaited before the host is disposed

namespace Events.EntityFramework.Tests;

/// <summary>A test of the inbox: an application that receives two events, and a delivery to it.</summary>
public abstract class InboxTest(TestDatabase database) : OutboxTest(database)
{
    protected const string Control = "launch-control";
    protected const string Source = "/Mission.Control";

    protected IHost Build(Action<IServiceCollection>? services = null) =>
        Build(
            new FakeSender(),
            services: collection =>
            {
                collection.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Information));
                collection.AddInboxEvent<LaunchContext, Launched>(Control, nameof(Launched));
                collection.AddInboxEvent<LaunchContext, Held>(Control, nameof(Held));
                services?.Invoke(collection);
            }
        );

    protected static Task<Outcome> Receive(IHost host, string id, Func<LaunchContext, CancellationToken, Task<Outcome>> handler, string? source = Source, string subscription = Control) =>
        Receive<Launched>(host, id, (context, token, _) => handler(context, token), source, subscription);

    protected static Task<Outcome> Receive<TEvent>(IHost host, string id, Func<LaunchContext, CancellationToken, Task<Outcome>> handler) =>
        Receive<TEvent>(host, id, (context, token, _) => handler(context, token));

    protected static Task<Outcome> Receive(IHost host, string id, Func<LaunchContext, CancellationToken, IEventPublisher, Task<Outcome>> handler) => Receive<Launched>(host, id, handler);

    /// <summary>What a delivery does: it has a scope of its own, which the inbox shares with the handler.</summary>
    protected static async Task<Outcome> Receive<TEvent>(IHost host, string id, Func<LaunchContext, CancellationToken, IEventPublisher, Task<Outcome>> handler, string? source = Source, string subscription = Control)
    {
        // On a thread of its own, as a broker's client does it: SQLite's client waits for the other writer on the thread that asks.
        await Task.Yield();
        await using var scope = host.Services.CreateAsyncScope();
        return await Inbox<TEvent>(scope, subscription)
           .HandleAsync(id, source, token => new(handler(scope.ServiceProvider.GetRequiredService<LaunchContext>(), token, scope.ServiceProvider.GetRequiredService<IEventPublisher>())), Cancellation);
    }

    protected static IEventInbox<TEvent, Outcome> Inbox<TEvent>(AsyncServiceScope scope, string subscription = Control) =>
        scope.ServiceProvider.GetServices<IEventInbox<TEvent, Outcome>>().Single(inbox => inbox.Subscription == subscription);

    protected static Func<LaunchContext, CancellationToken, Task<Outcome>> Launch(string pad) =>
        async (context, token) =>
        {
            context.Launches.Add(new() { Pad = pad });
            await context.SaveChangesAsync(token);
            return new Done();
        };

    protected Task Disconnect(int session) => Database.Disconnect(ConnectionString, session, Cancellation);

    /// <summary>Ends the session of a context in a transaction, and waits until its client knows.</summary>
    protected async Task LoseConnection(LaunchContext context, CancellationToken cancellationToken)
    {
        var (connection, transaction) = (context.Database.GetDbConnection(), context.Database.CurrentTransaction!.GetDbTransaction());
        await Disconnect(Database.SessionOf(connection));
        await Wait.Until(() => Database.HasNoticed(connection, transaction, cancellationToken), cancellationToken);
    }

    protected Task<int?> WaitingForALock() => Database.WaitingForALock(ConnectionString, Cancellation);

    protected static Task<List<string>> Pads(IHost host) => host.WithContext(context => context.Launches.Select(launch => launch.Pad).ToListAsync(Cancellation));

    protected static Task<int> Handled(IHost host) => host.WithContext(context => context.Set<InboxMessage>().CountAsync(Cancellation));

    /// <summary>No broker's host lists it.</summary>
    protected sealed record Counted;

    protected sealed class Clients : IEventPusher<Launched>, IEventPusher<Counted>
    {
        public ConcurrentQueue<string> Pushed { get; } = [];

        /// <summary>What another connection sees when an event is pushed.</summary>
        public Func<Task<string>> State { get; set; } = () => Task.FromResult("");

        public void Register(IServiceCollection services) => services.AddSingleton<IEventPusher<Launched>>(this).AddSingleton<IEventPusher<Counted>>(this);

        public async ValueTask PushAsync(PublishedEvent<Launched> published, CancellationToken cancellationToken) => Pushed.Enqueue($"launched, {await State()}");

        public async ValueTask PushAsync(PublishedEvent<Counted> published, CancellationToken cancellationToken) => Pushed.Enqueue($"counted, {await State()}");
    }
}
