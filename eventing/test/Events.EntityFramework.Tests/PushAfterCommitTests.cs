using System.Collections.Concurrent;
using System.Data.Common;
using System.Diagnostics;
using System.Transactions;
using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.EntityFramework;

namespace Events.EntityFramework.Tests;

/// <summary>
///     An event that is in the outbox and goes to connected clients too is pushed to them once its transaction is committed, once, and never when
///     it isn't.
/// </summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class PushAfterCommitTests(TestDatabase database) : OutboxTest(database)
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

    [Test]
    [Arguments("rollback")]
    [Arguments("rollback sync")]
    [Arguments("dispose")]
    [Arguments("failed commit")]
    [Arguments("scope ends")]
    public async Task Should_Not_Push_What_Is_Not_Committed(string how)
    {
        var clients = new Clients();
        using var host = Build(clients, how == "failed commit" ? services => services.ConfigureDbContext<LaunchContext>(options => options.AddInterceptors(new FailingCommit())) : null);
        await using (var app = new Scope(host))
        {
            var transaction = await app.Context.Database.BeginTransactionAsync(Cancellation);
            await app.Publish("39A");
            await app.Save();
            await app.PublishOnlyToClients("40");
            switch (how)
            {
                case "rollback":
                    await transaction.RollbackAsync(Cancellation);
                    break;
                case "rollback sync":
                    // ReSharper disable once MethodHasAsyncOverloadWithCancellation
                    transaction.Rollback();
                    break;
                case "dispose":
                    await transaction.DisposeAsync();
                    break;
                case "failed commit":
                    await Assert.That(async () => await transaction.CommitAsync(Cancellation)).Throws<TimeoutException>();
                    await transaction.DisposeAsync();
                    break;
                default:
                    // The scope ends with it open.
                    break;
            }

            if (how != "scope ends")
            {
                // The context goes on, and what it does next is pushed without what was undone.
                app.Forget();
                await app.Publish("41");
                await app.Save();
            }
        }

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(how == "scope ends" ? [] : (string[])["41"]);
        // The application decided the others itself. Nobody knows what became of a commit whose answer was lost.
        await Logs.Of(LogLevel.Warning).Count().Should().BeEqualTo(how == "failed commit" ? 2 : 0);
    }

    [Test]
    public async Task Should_Not_Push_When_The_Save_Fails()
    {
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);

        await app.Publish("39A");
        app.Context.Bookings.Add(new() { Id = 7 });
        await using (var other = new Scope(host))
        {
            other.Context.Bookings.Add(new() { Id = 7 });
            await other.Save();
        }

        await Assert.That(async () => await app.Save()).Throws<DbUpdateException>();
        await Pushes(host);
        await clients.Pushed.Should().BeEmpty();

        // The event is still an addition, so the next save has it.
        app.Context.Entry(app.Context.Bookings.Local.Single()).State = EntityState.Detached;
        await app.Save();
        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A"]);
    }

    // The loop most applications use savepoints for: what fails is undone, and the rest goes on.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Not_Push_What_Is_Rolled_Back_To_A_Savepoint(bool sync)
    {
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);
        await using var transaction = await app.Context.Database.BeginTransactionAsync(Cancellation);

        await app.PublishOnlyToClients("before");
        foreach (var pad in new[] { "1", "2 fails", "3", "4 fails" })
        {
            await transaction.CreateSavepointAsync("pad", Cancellation);
            await app.Publish(pad);
            await app.Save();
            if (!pad.Contains("fails", StringComparison.Ordinal)) continue;
            await transaction.RollbackToSavepointAsync("pad", Cancellation);
            // SQLite gives the number of its row to the next event.
            app.Forget();
        }

        await app.Publish("5");
        await app.Save();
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
        await clients.Pushed.Should().BeEquivalentTo(["before", "1", "3", "5"], CollectionOrdering.Matching);
        await ( await Waiting(host) ).Should().BeEqualTo(3);
    }

    // No client gets the second event, so nothing waits for its commit. On SQLite its row has the number the first one's had.
    [Test]
    public async Task Should_Not_Push_What_Was_Undone_When_Another_Event_Has_Its_Number()
    {
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);
        await using var transaction = await app.Context.Database.BeginTransactionAsync(Cancellation);

        await transaction.CreateSavepointAsync("pad", Cancellation);
        await app.Publish("undone");
        await app.Save();
        await transaction.RollbackToSavepointAsync("pad", Cancellation);
        app.Forget();
        await app.Publisher.PublishAsync(new Held("weather"), cancellationToken: Cancellation);
        await app.Save();
        await transaction.CommitAsync(Cancellation);

        await Pushes(host);
        await clients.Pushed.Should().BeEmpty();
        await ( await Waiting(host) ).Should().BeEqualTo(1);
    }

    // Nothing says whether an event without a row was undone, and a push can't be taken back.
    [Test]
    public async Task Should_Not_Push_What_A_Savepoint_May_Have_Undone()
    {
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);
        await using var transaction = await app.Context.Database.BeginTransactionAsync(Cancellation);

        await transaction.CreateSavepointAsync("pad", Cancellation);
        await app.PublishOnlyToClients("undone");
        await transaction.RollbackToSavepointAsync("pad", Cancellation);
        await transaction.ReleaseSavepointAsync("pad", Cancellation);
        await app.PublishOnlyToClients("after");
        await transaction.CommitAsync(Cancellation);

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["after"]);
        await Logs.Of(LogLevel.Warning).Should().HaveSingleItem();
    }

    // PostgreSQL answers the commit of a transaction in which a statement failed with a rollback, and Npgsql doesn't say so. SQL Server commits
    // what the other statements did.
    [Test]
    [Arguments("statement", false)]
    [Arguments("statement", true)]
    [Arguments("cancelled query", false)]
    [Arguments("save", false)]
    [Arguments("reading", false)]
    public async Task Should_Not_Push_When_The_Database_Turns_The_Commit_Into_A_Rollback(string failure, bool sync)
    {
        if (failure == "cancelled query") SkipSqlite("cancels no statement that runs");
        var clients = new Clients();
        using var host = Build(clients);
        await host.WithContext(context => { context.Bookings.Add(new() { Id = 7 }); return context.SaveChangesAsync(Cancellation); });
        await using var app = new Scope(host);
        app.Context.Database.AutoSavepointsEnabled = false;
        await using var transaction = await app.Context.Database.BeginTransactionAsync(Cancellation);
        await app.Publish("39A");
        await app.Save();
        await app.PublishOnlyToClients("40");

        await Assert.That(() => Fail(app.Context, failure)).Throws<Exception>();
        // ReSharper disable once MethodHasAsyncOverloadWithCancellation
        if (sync) transaction.Commit();
        else await transaction.CommitAsync(Cancellation);

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(Committed("39A", "40"), CollectionOrdering.Matching);
        await ( await Waiting(host) ).Should().BeEqualTo(Committed("39A").Length);
    }

    // The same, where no DbContext commits. With the connection open the scope completes without an error.
    [Test]
    [Arguments("statement")]
    [Arguments("cancelled query")]
    [Arguments("save")]
    [Arguments("reading")]
    public async Task Should_Not_Push_When_The_Database_Rolls_A_TransactionScope_Back(string failure)
    {
        SkipSqlite("has no support for System.Transactions");
        var clients = new Clients();
        using var host = Build(clients);
        await host.WithContext(context => { context.Bookings.Add(new() { Id = 7 }); return context.SaveChangesAsync(Cancellation); });
        await using var app = new Scope(host);
        using (var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
        {
            await app.Context.Database.OpenConnectionAsync(Cancellation);
            await app.Publish("39A");
            await app.Save();
            await Assert.That(() => Fail(app.Context, failure)).Throws<Exception>();
            transaction.Complete();
        }

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(Committed("39A"));
        await ( await Waiting(host) ).Should().BeEqualTo(Committed("39A").Length);
    }

    // The statement failed, and the application went back to before it.
    [Test]
    public async Task Should_Push_When_A_TransactionScope_Recovered_From_A_Failure()
    {
        SkipSqlite("has no support for System.Transactions");
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);
        using (var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
        {
            await app.Context.Database.OpenConnectionAsync(Cancellation);
            await app.Publish("39A");
            await app.Save();
            await app.Context.Database.ExecuteSqlRawAsync(Database.Savepoint("pad"), Cancellation);
            await Assert.That(() => Fail(app.Context, "statement")).Throws<Exception>();
            await app.Context.Database.ExecuteSqlRawAsync(Database.RollbackToSavepoint("pad"), Cancellation);
            transaction.Complete();
        }

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A"]);
        await Logs.Of(LogLevel.Warning).Should().BeEmpty();
    }

    // A pooled context can have gone to another request before the transaction it published in is over.
    [Test]
    public async Task Should_Not_Ask_The_Connection_Of_The_Next_Request_With_A_Pooled_Context()
    {
        SkipSqlite("has no support for System.Transactions");
        var clients = new Clients();
        using var host = Build(
            clients,
            services =>
            {
                services.RemoveAll<LaunchContext>();
                services.RemoveAll<DbContextOptions<LaunchContext>>();
                services.AddDbContextPool<LaunchContext>(_ => { }, poolSize: 1);
            }
        );
        Scope next;
        using (var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
        {
            LaunchContext first;
            await using (var app = new Scope(host))
            {
                first = app.Context;
                await app.Publish("39A");
                await app.Save();
            }

            using (new TransactionScope(TransactionScopeOption.Suppress, TransactionScopeAsyncFlowOption.Enabled))
            {
                next = new(host);
                await next.Context.Should().BeSameReferenceAs(first);
                await next.Context.Database.BeginTransactionAsync(Cancellation);
                await Assert.That(() => Fail(next.Context, "statement")).Throws<Exception>();
            }

            transaction.Complete();
        }

        await next.DisposeAsync();
        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A"]);
    }

    // Looking whether a transaction was aborted reads no table: each would have read the other's row, and one of them would fail.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Not_Make_Serializable_Transactions_Conflict(bool begunElsewhere)
    {
        SkipSqlite("has one writer at a time, so no transaction is open beside another");
        var clients = new Clients();
        using var host = Build(clients);
        await using var first = new Scope(host);
        await using var second = new Scope(host);
        await using var one = await Begin(first.Context);
        await using var other = await Begin(second.Context);
        // Takes its snapshot.
        await second.Context.Database.ExecuteSqlRawAsync("SELECT 1", Cancellation);

        await first.Publish("39A");
        await first.Save();
        await one.CommitAsync(Cancellation);
        await second.Publish("40");
        await second.Save();
        await other.CommitAsync(Cancellation);

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A", "40"]);

        async Task<IDbContextTransaction> Begin(LaunchContext context)
        {
            if (!begunElsewhere) return await context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, Cancellation);
            await context.Database.OpenConnectionAsync(Cancellation);
            return ( await context.Database.UseTransactionAsync(await context.Database.GetDbConnection().BeginTransactionAsync(System.Data.IsolationLevel.Serializable, Cancellation), Cancellation) )!;
        }
    }

    // It refuses a query in a transaction it didn't begin, which must not become the commit's failure.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Commit_Outside_The_Strategy_That_Retries(bool inDoubt)
    {
        var clients = new Clients();
        using var host = Build(clients, services => services.ConfigureDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, retries: true)));
        await using var app = new Scope(host);
        await using var transaction = await app.Context.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            var begun = await app.Context.Database.BeginTransactionAsync(Cancellation);
            await begun.CreateSavepointAsync("pad", Cancellation);
            await app.Publish("39A");
            await app.Save();
            return begun;
        });
        if (inDoubt)
        {
            await transaction.CreateSavepointAsync("next", Cancellation);
            await transaction.RollbackToSavepointAsync("next", Cancellation);
        }

        await transaction.CommitAsync(Cancellation);

        await ( await Waiting(host) ).Should().BeEqualTo(1);
        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(inDoubt ? [] : (string[])["39A"]);
        await Logs.Of(LogLevel.Warning).Count().Should().BeEqualTo(inDoubt ? 1 : 0);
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
        using var host = Build(clients);
        await using var app = new Scope(host);

        using (var ambient = how == "scope" ? new TransactionScope(TransactionScopeAsyncFlowOption.Enabled) : null)
        {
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

        await pushing.Task.WaitAsync(TimeSpan.FromSeconds(30), Cancellation);
        await ( await host.WithContext(context => context.Launches.CountAsync(Cancellation)) ).Should().BeEqualTo(1);
        // It wasn't given up meanwhile, which is what a commit that waits comes to in the end.
        await clients.Tokens.Single().IsCancellationRequested.Should().BeFalse();
        await clients.Pushed.Should().BeEmpty();

        backplane.SetResult();
        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A"]);
    }

    // The scope that published is gone by the time its row is looked for.
    [Test]
    public async Task Should_Push_What_A_Savepoint_Did_Not_Undo_When_Its_Scope_Is_Gone()
    {
        var clients = new Clients();
        using var host = Build(clients);
        await using var outer = new Scope(host);
        await using var transaction = await outer.Context.Database.BeginTransactionAsync(Cancellation);
        await transaction.CreateSavepointAsync("first", Cancellation);
        await using (var inner = new Scope(host))
        {
            inner.Context.Database.SetDbConnection(outer.Context.Database.GetDbConnection());
            await inner.Context.Database.UseTransactionAsync(transaction.GetDbTransaction(), Cancellation);
            await inner.Publish("inner");
            await inner.Save();
        }

        await transaction.CreateSavepointAsync("second", Cancellation);
        await transaction.RollbackToSavepointAsync("second", Cancellation);
        await transaction.CommitAsync(Cancellation);

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["inner"]);
    }

    // The first save isn't accepted, and the row it wrote is rolled back. The next writes another.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Push_What_Is_Saved_Again_After_A_Rollback(bool inTransaction)
    {
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);
        await app.Publish("39A");
        await using (var first = await app.Context.Database.BeginTransactionAsync(Cancellation))
        {
            await app.Context.SaveChangesAsync(false, Cancellation);
            await first.RollbackAsync(Cancellation);
        }

        await Pushes(host);
        await clients.Pushed.Should().BeEmpty();
        await using (var second = inTransaction ? await app.Context.Database.BeginTransactionAsync(Cancellation) : null)
        {
            await app.Save();
            if (second is { }) await second.CommitAsync(Cancellation);
        }

        await app.Save();

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A"]);
        await ( await Waiting(host) ).Should().BeEqualTo(1);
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

    // The one that joined doesn't hear that the first context gave its transaction up, and the driver uses the object again.
    [Test]
    public async Task Should_Forget_A_Transaction_That_Was_Given_Up_While_Another_Context_Has_It()
    {
        var clients = new Clients();
        using var host = Build(clients);
        await using var connection = Database.Connect(ConnectionString);
        await connection.OpenAsync(Cancellation);
        await using var first = new Scope(host);
        await using var joined = new Scope(host);
        await using var next = new Scope(host);
        foreach (var scope in new[] { first, joined, next }) scope.Context.Database.SetDbConnection(connection);
        await using (var transaction = await first.Context.Database.BeginTransactionAsync(Cancellation))
        {
            await joined.Context.Database.UseTransactionAsync(transaction.GetDbTransaction(), Cancellation);
            await joined.Publish("undone");
            await joined.Save();
            await joined.PublishOnlyToClients("undone too");
        }

        await next.Context.Database.UseTransactionAsync(await connection.BeginTransactionAsync(Cancellation), Cancellation);
        await next.Publish("39A");
        await next.Save();
        await next.Context.Database.CommitTransactionAsync(Cancellation);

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

    // Entity Framework Core has a savepoint of its own for every save in a transaction, and rolls back to it when the save fails.
    [Test]
    public async Task Should_Push_What_Was_Saved_Before_A_Save_That_Failed()
    {
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);
        await using var transaction = await app.Context.Database.BeginTransactionAsync(Cancellation);

        app.Context.Bookings.Add(new() { Id = 7 });
        await app.Publish("39A");
        await app.PublishOnlyToClients("40");
        await app.Save();
        app.Context.ChangeTracker.Clear();
        app.Context.Bookings.Add(new() { Id = 7 });
        await app.Publish("fails");
        await Assert.That(async () => await app.Save()).Throws<DbUpdateException>();
        app.Context.ChangeTracker.Clear();
        await transaction.CommitAsync(Cancellation);

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A", "40"], CollectionOrdering.Matching);
    }

    // The pattern of Entity Framework Core's docs: the changes stay pending until the transaction is known to be committed.
    [Test]
    public async Task Should_Push_Once_When_A_Transaction_Is_Retried()
    {
        var clients = new Clients();
        var failing = new FailingCommit();
        using var host = Build(clients, services => services.ConfigureDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, ConnectionString, retries: true).AddInterceptors(failing)));
        await using var app = new Scope(host);
        await app.Publish("39A");

        await app.Context.Database.CreateExecutionStrategy()
                 .ExecuteInTransactionAsync(async token => await app.Context.SaveChangesAsync(acceptAllChangesOnSuccess: false, token), _ => Task.FromResult(false), Cancellation);
        app.Context.ChangeTracker.AcceptAllChanges();
        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A"]);

        // Accepted now, but this save is not the one that wrote it.
        await app.Publish("40");
        await app.Save();

        await failing.Commits.Should().BeEqualTo(2);
        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A", "40"], CollectionOrdering.Matching);
        await ( await Waiting(host) ).Should().BeEqualTo(2);
    }

    [Test]
    public async Task Should_Push_Once_When_The_Whole_Work_Is_Retried()
    {
        var clients = new Clients();
        using var host = Build(
            clients,
            services => services.ConfigureDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, ConnectionString, retries: true).AddInterceptors(new FailingCommit()))
        );
        await using var app = new Scope(host);
        var attempts = 0;

        await app.Context.Database.CreateExecutionStrategy()
                 .ExecuteAsync(
                      async () =>
                      {
                          app.Context.ChangeTracker.Clear();
                          await using var transaction = await app.Context.Database.BeginTransactionAsync(Cancellation);
                          await app.Publish($"attempt {++attempts}");
                          await app.Save();
                          await transaction.CommitAsync(Cancellation);
                      }
                  );

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["attempt 2"]);
        await ( await Waiting(host) ).Should().BeEqualTo(1);
    }

    // A failover, between the last statement and the commit. Only what the driver says of it tells the strategy to try again.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Let_A_Strategy_Retry_When_The_Connection_Is_Lost_Before_The_Commit(bool sync)
    {
        SkipSqlite("is a file, so there is no session to lose");
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);
        var attempts = 0;

        await new RetryDriver(app.Context).ExecuteAsync(
            async () =>
            {
                app.Context.ChangeTracker.Clear();
                await using var transaction = await app.Context.Database.BeginTransactionAsync(Cancellation);
                await app.Publish($"attempt {++attempts}");
                await app.Save();
                if (attempts == 1) await Database.Disconnect(ConnectionString, Database.SessionOf(app.Context.Database.GetDbConnection()), Cancellation);
                if (sync)
                {
                    // ReSharper disable once MethodHasAsyncOverloadWithCancellation
                    transaction.Commit();
                }
                else
                {
                    await transaction.CommitAsync(Cancellation);
                }
            }
        );

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["attempt 2"]);
        await ( await Waiting(host) ).Should().BeEqualTo(1);
    }

    // The scope that published can be over when the context that began the transaction commits it.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Push_When_The_Context_That_Shares_Its_Transaction_Commits(bool commit)
    {
        var clients = new Clients();
        using var host = Build(clients);
        await using var outer = new Scope(host);
        await using var transaction = await outer.Context.Database.BeginTransactionAsync(Cancellation);

        await outer.Publish("outer 1");
        await using (var inner = new Scope(host))
        {
            inner.Context.Database.SetDbConnection(outer.Context.Database.GetDbConnection());
            await inner.Context.Database.UseTransactionAsync(transaction.GetDbTransaction(), Cancellation);
            await inner.Publish("inner");
            await inner.Save();
        }

        await outer.Save();
        await Pushes(host);
        await clients.Pushed.Should().BeEmpty();
        if (commit)
        {
            await transaction.CommitAsync(Cancellation);
        }
        else
        {
            await transaction.RollbackAsync(Cancellation);
        }

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(commit ? ["outer 1", "inner"] : (string[])[], CollectionOrdering.Matching);
        await Logs.Of(LogLevel.Warning).Should().BeEmpty();
    }

    // A transaction of the driver. Only a commit through the context is seen.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Push_When_A_Transaction_Begun_Elsewhere_Is_Committed_By_The_Context(bool byContext)
    {
        var clients = new Clients();
        using var host = Build(clients);
        await using var connection = Database.Connect(ConnectionString);
        await connection.OpenAsync(Cancellation);
        await using var transaction = await connection.BeginTransactionAsync(Cancellation);
        await using (var app = new Scope(host))
        {
            app.Context.Database.SetDbConnection(connection);
            await app.Context.Database.UseTransactionAsync(transaction, Cancellation);
            await app.Publish("39A");
            await app.PublishOnlyToClients("40");
            await app.Save();
            if (byContext)
            {
                await app.Context.Database.CommitTransactionAsync(Cancellation);
            }
            else
            {
                await transaction.CommitAsync(Cancellation);
            }
        }

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(byContext ? ["39A", "40"] : (string[])[], CollectionOrdering.Matching);
        await Logs.Of(LogLevel.Warning).Count(message => message.Contains("Database.CommitTransactionAsync", StringComparison.Ordinal)).Should().BeEqualTo(byContext ? 0 : 2);
    }

    // Npgsql has one object for all the transactions of a connection, so the object says nothing about which one it is.
    [Test]
    public async Task Should_Not_Take_The_Next_Transaction_Of_The_Driver_For_The_One_Before()
    {
        var clients = new Clients();
        using var host = Build(clients);
        await using var connection = Database.Connect(ConnectionString);
        await connection.OpenAsync(Cancellation);
        await using var first = new Scope(host);
        first.Context.Database.SetDbConnection(connection);
        var undone = await connection.BeginTransactionAsync(Cancellation);
        await first.Context.Database.UseTransactionAsync(undone, Cancellation);
        await first.Publish("undone");
        await first.PublishOnlyToClients("undone");
        await first.Save();
        await undone.RollbackAsync(Cancellation);

        await using var second = new Scope(host);
        second.Context.Database.SetDbConnection(connection);
        var next = await connection.BeginTransactionAsync(Cancellation);
        if (Database.Kind == DatabaseKind.PostgreSql) await next.Should().BeSameReferenceAs(undone);
        await second.Context.Database.UseTransactionAsync(next, Cancellation);
        await second.Publish("39A");
        await second.PublishOnlyToClients("40");
        await second.Save();
        await second.Context.Database.CommitTransactionAsync(Cancellation);

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A", "40"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Push_When_A_TransactionScope_Completes(bool complete)
    {
        SkipSqlite("has no support for System.Transactions");
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);

        using (var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
        {
            await app.Publish("1");
            await app.Save();
            await app.PublishOnlyToClients("2");
            await app.Publish("3");
            await app.Save();
            await Pushes(host);
            await clients.Pushed.Should().BeEmpty();
            if (complete) transaction.Complete();
        }

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(complete ? ["1", "2", "3"] : (string[])[], CollectionOrdering.Matching);
        await clients.Ambient.Should().BeEqualTo(0);
        await ( await Waiting(host) ).Should().BeEqualTo(complete ? 2 : 0);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Push_When_The_Transaction_A_Context_Is_Enlisted_In_Commits(bool commit)
    {
        SkipSqlite("has no support for System.Transactions");
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);
        using var transaction = new CommittableTransaction();

        await app.Context.Database.OpenConnectionAsync(Cancellation);
        app.Context.Database.EnlistTransaction(transaction);
        await app.Publish("39A");
        await app.Save();
        await Pushes(host);
        await clients.Pushed.Should().BeEmpty();
        if (commit)
        {
            transaction.Commit();
        }
        else
        {
            transaction.Rollback();
        }

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(commit ? ["39A"] : (string[])[]);
    }

    [Test]
    public async Task Should_Not_Carry_Pushes_Over_To_The_Next_Use_Of_A_Pooled_Context()
    {
        var clients = new Clients();
        using var host = Build(
            clients,
            services =>
            {
                services.RemoveAll<LaunchContext>();
                services.RemoveAll<DbContextOptions<LaunchContext>>();
                services.AddDbContextPool<LaunchContext>(_ => { }, poolSize: 1);
            }
        );
        LaunchContext first;
        await using (var app = new Scope(host))
        {
            first = app.Context;
            await app.Publish("never saved");
        }

        await using (var app = new Scope(host))
        {
            await app.Context.Should().BeSameReferenceAs(first);
            await app.Context.Database.BeginTransactionAsync(Cancellation);
            await app.Publish("never committed");
            await app.Save();
            await app.PublishOnlyToClients("never committed");
        }

        await using (var app = new Scope(host))
        {
            await app.Context.Should().BeSameReferenceAs(first);
            await using var transaction = await app.Context.Database.BeginTransactionAsync(Cancellation);
            await app.Publish("39A");
            await app.Save();
            await transaction.CommitAsync(Cancellation);
        }

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A"]);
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

    private IHost Build(Clients clients, Action<IServiceCollection>? services = null) =>
        Build(
            new FakeSender(),
            services: collection =>
            {
                clients.Register(collection);
                services?.Invoke(collection);
            }
        );

    /// <summary>What is left after the commit of a transaction in which a statement failed.</summary>
    private string[] Committed(params string[] pads) => Database.FailureEndsTransaction ? [] : pads;

    /// <summary>Makes a statement fail, after which PostgreSQL refuses every other one in the transaction.</summary>
    private async Task Fail(LaunchContext context, string how)
    {
        switch (how)
        {
            case "statement":
                await context.Database.ExecuteSqlRawAsync(Database.FailingStatement, Cancellation);
                break;
            case "cancelled query":
                using (var soon = new CancellationTokenSource(TimeSpan.FromMilliseconds(200)))
                {
                    await context.Database.ExecuteSqlRawAsync(Database.Sleep, soon.Token);
                }

                break;
            case "save":
                context.Bookings.Add(new() { Id = 7 });
                await context.SaveChangesAsync(Cancellation);
                break;
            case "reading":
                // The third row fails, when the statement has begun to answer.
                await context.Database.SqlQueryRaw<int>(Database.FailingQuery).ToListAsync(Cancellation);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(how), how, null);
        }
    }

    /// <summary>No broker's host lists it.</summary>
    private sealed record Counted(string Pad);

    /// <summary>What a request has.</summary>
    /// <summary>Tries again for every error of the driver, whichever number this server ends a session with.</summary>
    private sealed class RetryDriver(DbContext context) : ExecutionStrategy(context, 3, TimeSpan.FromMilliseconds(100))
    {
        protected override bool ShouldRetryOn(Exception exception) => exception is DbException;
    }

    private sealed class Scope(IHost host) : IAsyncDisposable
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
    private sealed class Clients : IEventPusher<Launched>, IEventPusher<Counted>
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
    private sealed class FailingCommit : DbTransactionInterceptor
    {
        public int Commits { get; private set; }

        public override ValueTask<InterceptionResult> TransactionCommittingAsync(
            DbTransaction transaction,
            TransactionEventData eventData,
            InterceptionResult result,
            CancellationToken cancellationToken = default
        ) => ++Commits == 1 ? throw new TimeoutException("The connection is gone.") : new(result);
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
