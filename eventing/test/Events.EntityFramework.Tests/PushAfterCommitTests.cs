using System.Data.Common;
using System.Diagnostics;
using System.Transactions;
using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.EntityFramework;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.EntityFramework.Tests;

/// <summary>
///     An event that is in the outbox and goes to connected clients too is pushed to them once its transaction is committed, once, and never when
///     it isn't.
/// </summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class PushAfterCommitTests(TestDatabase database) : PushTest(database)
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Push_When_The_Changes_Are_Saved(bool sync)
    {
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);

        // Two rows, so the save is a transaction of Entity Framework Core's own.
        app.Context.Launches.Add(new() { Pad = "39A" });
        await app.Publish("39A");
        await Pushes(host);
        await clients.Pushed.Should().BeEmpty();
        await app.Save(sync);
        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A"]);

        // One row, which needs none.
        await app.Publish("40");
        await app.Save(sync);
        await app.Save(sync);

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A", "40"], CollectionOrdering.Matching);
        await ( await Waiting(host) ).Should().BeEqualTo(2);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Push_In_Order_When_A_Transaction_Of_Several_Saves_Is_Committed(bool sync)
    {
        var clients = new Clients();
        var committed = -1;
        using var host = Build(clients);
        // Another connection sees what is committed already.
        clients.OnPush = async _ => committed = await Waiting(host);
        await using var app = new Scope(host);
        await using var transaction = await app.Context.Database.BeginTransactionAsync(Cancellation);

        await app.Publish("1");
        await app.Publish("2");
        await app.Save(sync);
        // Only a client transport lists this one. The outbox saves the next one after it was published.
        await app.PublishOnlyToClients("3");
        await app.Publish("4");
        await app.PublishOnlyToClients("5");
        await app.Save(sync);
        await Pushes(host);
        await clients.Pushed.Should().BeEmpty();
        if (sync)
        {
            // ReSharper disable once MethodHasAsyncOverloadWithCancellation
            transaction.Commit();
        }
        else
        {
            await transaction.CommitAsync(Cancellation);
        }

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["1", "2", "3", "4", "5"], CollectionOrdering.Matching);
        await committed.Should().BeEqualTo(3);
    }

    // The tables aren't migrated yet, and the application's own changes have nothing to do with it.
    [Test]
    public async Task Should_Not_Need_The_Table_For_Events_Only_Clients_Get()
    {
        var clients = new Clients();
        using var host = Build(clients);
        await host.WithContext(context => context.Database.ExecuteSqlRawAsync("DROP TABLE \"LaunchPadOutbox\"; DROP TABLE \"LaunchPadOutboxLease\"; DROP TABLE \"LaunchPadInbox\"", Cancellation));
        await using var app = new Scope(host);
        await using var transaction = await app.Context.Database.BeginTransactionAsync(Cancellation);

        await app.PublishOnlyToClients("39A");
        await transaction.CommitAsync(Cancellation);

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A"]);
    }

    // As with a backplane that is away. The application has one connection, so nobody else gets one while a commit keeps it.
    [Test]
    [Arguments("save")]
    [Arguments("save sync")]
    [Arguments("transaction")]
    [Arguments("transaction sync")]
    [Arguments("scope")]
    [Arguments("only clients")]
    public async Task Should_Not_Keep_The_Connection_For_A_Push(string how)
    {
        if (how == "scope") SkipSqlite("has no support for System.Transactions");
        ConnectionString = Database.WithConnections(ConnectionString, 1);
        var (pushing, backplane) = (new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously), new TaskCompletionSource());
        var clients = new Clients
        {
            OnPush = _ =>
            {
                pushing.TrySetResult();
                return backplane.Task;
            },
        };
        // The push has all the time there is, so a commit that waits for it doesn't end.
        using var host = Build(clients, services => services.AddSingleton<TimeProvider>(new FakeTimeProvider()));
        await using var app = new Scope(host);

        await Task.Run(Commit, Cancellation).WaitAsync(Wait.Limit, Cancellation);

        await pushing.Task.WaitAsync(TimeSpan.FromSeconds(30), Cancellation);
        await ( await host.WithContext(context => context.Launches.CountAsync(Cancellation)) ).Should().BeEqualTo(1);
        await clients.Pushed.Should().BeEmpty();

        backplane.SetResult();
        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A"]);

        async Task Commit()
        {
            using var ambient = how == "scope" ? new TransactionScope(TransactionScopeAsyncFlowOption.Enabled) : null;
            await using var transaction = how is "scope" or "save" or "save sync" ? null : await app.Context.Database.BeginTransactionAsync(Cancellation);
            if (how == "only clients") await app.PublishOnlyToClients("39A");
            else await app.Publish("39A");
            app.Context.Launches.Add(new() { Pad = "39A" });
            await app.Save(how is "save sync" or "transaction sync");
            // ReSharper disable once MethodHasAsyncOverloadWithCancellation
            if (how == "transaction sync") transaction!.Commit();
            else if (transaction is { }) await transaction.CommitAsync(Cancellation);
            ambient?.Complete();
        }
    }

    // The context still shows the transaction that is over.
    [Test]
    public async Task Should_Push_At_Once_What_Is_Published_After_The_Commit()
    {
        var clients = new Clients();
        var hook = new AfterCommit();
        using var host = Build(clients, services => services.ConfigureDbContext<LaunchContext>(options => options.AddInterceptors(hook)));
        await using var outer = new Scope(host);
        await using var inner = new Scope(host);
        hook.Action = () => outer.PublishOnlyToClients("hook");
        await using var transaction = await outer.Context.Database.BeginTransactionAsync(Cancellation);
        inner.Context.Database.SetDbConnection(outer.Context.Database.GetDbConnection());
        await inner.Context.Database.UseTransactionAsync(transaction.GetDbTransaction(), Cancellation);

        await transaction.CommitAsync(Cancellation);
        await inner.PublishOnlyToClients("inner");

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["hook", "inner"], CollectionOrdering.Matching);
    }

    // Nothing says any more which transaction it is.
    [Test]
    public async Task Should_Push_At_Once_What_Is_Published_After_A_TransactionScope_Is_Complete()
    {
        SkipSqlite("has no support for System.Transactions");
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);
        using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
        transaction.Complete();
        clients.IsScopeComplete = true;

        await app.PublishOnlyToClients("39A");

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A"]);
    }

    [Test]
    public async Task Should_Take_Events_Only_Clients_Get_In_Parallel()
    {
        var clients = new Clients();
        using var host = Build(clients);
        for (var round = 0; round < 25; round++)
        {
            await using var app = new Scope(host);
            await Parallel.ForAsync(0, 8, new ParallelOptions { MaxDegreeOfParallelism = 8 }, (pad, _) => app.PublishOnlyToClients($"{pad}"));
        }

        await Pushes(host);
        await clients.Pushed.Count.Should().BeEqualTo(200);
    }

    [Test]
    public async Task Should_Keep_Scopes_Apart()
    {
        var clients = new Clients();
        using var host = Build(clients);

        await Parallel.ForAsync(
            0,
            60,
            new ParallelOptions { MaxDegreeOfParallelism = 12, CancellationToken = Cancellation },
            async (i, token) =>
            {
                await using var app = new Scope(host);
                await using var transaction = await app.Context.Database.BeginTransactionAsync(token);
                await app.Publish($"{i}");
                await app.Save();
                await app.PublishOnlyToClients($"{i} clients");
                if (i % 2 == 0) await transaction.CommitAsync(token);
            }
        );

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(Enumerable.Range(0, 60).Where(i => i % 2 == 0).SelectMany(i => new[] { $"{i}", $"{i} clients" }));
    }

    [Test]
    public async Task Should_Push_At_Once_Outside_A_Transaction_What_Only_Clients_Get()
    {
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);

        app.Context.Launches.Add(new() { Pad = "39A" });
        await app.PublishOnlyToClients("39A");
        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A"]);

        // Nor does a context the application is done with stand in its way.
        await app.Context.DisposeAsync();
        await app.PublishOnlyToClients("40");
        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A", "40"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Not_Fail_A_Commit_When_A_Push_Fails()
    {
        var clients = new Clients { OnPush = pad => pad == "39A" ? throw new InvalidOperationException("no JSON metadata") : Task.CompletedTask };
        var others = new Clients();
        using var host = Build(clients, services => others.Register(services));
        await using var app = new Scope(host);
        await using var transaction = await app.Context.Database.BeginTransactionAsync(Cancellation);

        await app.Publish("39A");
        await app.Publish("40");
        await app.Save();
        await transaction.CommitAsync(Cancellation);

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["40"]);
        await others.Pushed.Should().BeEquivalentTo(["39A", "40"], CollectionOrdering.Matching);
        await ( await Waiting(host) ).Should().BeEqualTo(2);
        await Logs.Of(LogLevel.Error).Single().Should().Contain("was committed, but an event host could not push it");
    }

    // The caller disconnects while its request commits.
    [Test]
    public async Task Should_Push_When_The_Request_Is_Cancelled_After_The_Commit()
    {
        var clients = new Clients();
        using var request = new CancellationTokenSource();
        using var host = Build(clients, services => services.ConfigureDbContext<LaunchContext>(options => options.AddInterceptors(new CancelOnCommit(request))));
        await using var app = new Scope(host);
        await using var transaction = await app.Context.Database.BeginTransactionAsync(request.Token);

        await app.Publisher.PublishAsync(new Launched("39A"), cancellationToken: request.Token);
        await app.Context.SaveChangesAsync(request.Token);
        await transaction.CommitAsync(request.Token);

        await request.IsCancellationRequested.Should().BeTrue();
        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A"]);
        await clients.Tokens.Any(token => token.IsCancellationRequested).Should().BeFalse();
    }

    [Test]
    public async Task Should_Push_In_The_Trace_Of_The_Publish()
    {
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);
        await using var transaction = await app.Context.Database.BeginTransactionAsync(Cancellation);
        Activity.Current = null;
        ActivityTraceId trace;
        using (var request = new Activity("request") { ActivityTraceFlags = ActivityTraceFlags.Recorded }.SetIdFormat(ActivityIdFormat.W3C).Start())
        {
            trace = request.TraceId;
            await app.Publish("39A");
        }

        using (new Activity("something else") { ActivityTraceFlags = ActivityTraceFlags.Recorded }.SetIdFormat(ActivityIdFormat.W3C).Start())
        {
            await app.Save();
            await transaction.CommitAsync(Cancellation);
        }

        var message = await host.WithContext(context => context.Set<OutboxMessage>().SingleAsync(Cancellation));
        await Pushes(host);
        var send = clients.Sends.Single()!;
        await send.TraceId.Should().BeEqualTo(trace);
        await send.ParentId.Should().BeEqualTo(message.TraceParent);
    }

    // A context the application makes itself, with the outbox in its model: the event would be sent, and nobody could say when to push it.
    [Test]
    public async Task Should_Say_What_To_Do_When_Nothing_Sees_The_Commit()
    {
        var clients = new Clients();
        using var host = Build(
            clients,
            services =>
            {
                services.RemoveAll<LaunchContext>();
                services.AddScoped<LaunchContext>(_ => new WithOutbox(new DbContextOptionsBuilder<LaunchContext>().UseDatabase(Database.Kind, ConnectionString).Options));
            }
        );
        await using var app = new Scope(host);

        var thrown = await Assert.That(async () => await app.Publish("39A")).Throws<InvalidOperationException>();

        await thrown!.Message.Should().Contain("AddDbContext");
        await app.Context.ChangeTracker.Entries().Should().BeEmpty();
        await Pushes(host);
        await clients.Pushed.Should().BeEmpty();
    }

    /// <summary>Publishes while the end of the transaction is being reported.</summary>
    private sealed class AfterCommit : DbTransactionInterceptor
    {
        public Func<ValueTask>? Action { get; set; }

        public override async Task TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
        {
            if (Action is { }) await Action();
        }
    }

    /// <summary>Commits, and then the caller is gone before anyone hears of it.</summary>
    private sealed class CancelOnCommit(CancellationTokenSource request) : DbTransactionInterceptor
    {
        public override async ValueTask<InterceptionResult> TransactionCommittingAsync(
            DbTransaction transaction,
            TransactionEventData eventData,
            InterceptionResult result,
            CancellationToken cancellationToken = default
        )
        {
            await transaction.CommitAsync(cancellationToken);
            await request.CancelAsync();
            return InterceptionResult.Suppress();
        }
    }

    private sealed class WithOutbox(DbContextOptions<LaunchContext> options) : LaunchContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.AddLaunchPadEvents();
    }
}
