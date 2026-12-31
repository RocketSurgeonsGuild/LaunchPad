using System.Collections.Concurrent;
using System.Data.Common;
using System.Diagnostics;
using System.Transactions;
using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Rocket.Surgery.LaunchPad.Events;

namespace Events.EntityFramework.Tests;

/// <summary>A test of what connected clients get: an application whose events are in the outbox and go to clients in memory.</summary>
public abstract class PushTest(TestDatabase database) : OutboxTest(database)
{
    protected IHost Build(Clients clients, Action<IServiceCollection>? services = null) =>
        Build(
            new FakeSender(),
            services: collection =>
            {
                clients.Register(collection);
                services?.Invoke(collection);
            }
        );

    /// <summary>No broker's host lists it.</summary>
    protected sealed record Counted(string Pad);

    /// <summary>What a request has.</summary>
    protected sealed class Scope(IHost host) : IAsyncDisposable
    {
        private readonly AsyncServiceScope _scope = host.Services.CreateAsyncScope();

        public LaunchContext Context => _scope.ServiceProvider.GetRequiredService<LaunchContext>();

        public IEventPublisher Publisher => _scope.ServiceProvider.GetRequiredService<IEventPublisher>();

        public ValueTask Publish(string pad) => Publisher.PublishAsync(new Launched(pad), cancellationToken: Cancellation);

        public ValueTask PublishOnlyToClients(string pad) => Publisher.PublishAsync(new Counted(pad), cancellationToken: Cancellation);

        /// <summary>
        ///     Lets go of what was rolled back. On SQLite a new row gets the key of one that was, and Entity Framework Core refuses two entities
        ///     with one key, whosever they are.
        /// </summary>
        public void Forget()
        {
            if (Context.Database.IsSqlite()) Context.ChangeTracker.Clear();
        }

        // ReSharper disable once MethodHasAsyncOverloadWithCancellation
        public Task Save(bool sync = false) => sync ? Task.FromResult(Context.SaveChanges()) : Context.SaveChangesAsync(Cancellation);

        public ValueTask DisposeAsync() => _scope.DisposeAsync();
    }

    /// <summary>The clients of an event host, in memory.</summary>
    protected sealed class Clients : IEventPusher<Launched>, IEventPusher<Counted>
    {
        private int _ambient;

        public ConcurrentQueue<string> Pushed { get; } = [];

        public ConcurrentQueue<Activity?> Sends { get; } = [];

        public ConcurrentQueue<CancellationToken> Tokens { get; } = [];

        /// <summary>How often a transaction was around a push.</summary>
        public int Ambient => _ambient;

        public Func<string, Task>? OnPush { get; set; }

        /// <summary>Whether the push is in a TransactionScope that is complete, where asking for the transaction throws.</summary>
        public bool IsScopeComplete { get; set; }

        public void Register(IServiceCollection services) => services.AddSingleton<IEventPusher<Launched>>(this).AddSingleton<IEventPusher<Counted>>(this);

        public ValueTask PushAsync(PublishedEvent<Launched> published, CancellationToken cancellationToken) => Push(published, published.Event.Pad, cancellationToken);

        public ValueTask PushAsync(PublishedEvent<Counted> published, CancellationToken cancellationToken) => Push(published, published.Event.Pad, cancellationToken);

        private async ValueTask Push<TEvent>(PublishedEvent<TEvent> published, string pad, CancellationToken cancellationToken)
            where TEvent : notnull
        {
            using var send = SendingInstrumentation.StartSend("test", "clients", typeof(TEvent).Name, published);
            Sends.Enqueue(send);
            Tokens.Enqueue(cancellationToken);
            if (!IsScopeComplete && Transaction.Current is { }) Interlocked.Increment(ref _ambient);
            // Not done at once, as a backplane isn't.
            await Task.Yield();
            if (OnPush is { }) await OnPush(pad);
            Pushed.Enqueue(pad);
        }
    }

    /// <summary>The first commit fails before it reaches the database, in a way that is worth another try.</summary>
    protected sealed class FailingCommit : DbTransactionInterceptor
    {
        public int Commits { get; private set; }

        public override ValueTask<InterceptionResult> TransactionCommittingAsync(
            DbTransaction transaction,
            TransactionEventData eventData,
            InterceptionResult result,
            CancellationToken cancellationToken = default
        ) => ++Commits == 1 ? throw new TimeoutException("The connection is gone.") : new(result);
    }
}
