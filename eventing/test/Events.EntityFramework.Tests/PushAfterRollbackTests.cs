using System.Data.Common;
using System.Transactions;
using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Events.EntityFramework.Tests;

/// <summary>Nothing is pushed of what is rolled back, whole or to a savepoint, by the application or by the database, and all of what is not.</summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class PushAfterRollbackTests(TestDatabase database) : PushTest(database)
{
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

        await Fail(app.Context, failure);
        // ReSharper disable once MethodHasAsyncOverloadWithCancellation
        if (sync) transaction.Commit();
        else await transaction.CommitAsync(Cancellation);

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(Committed("39A", "40"), CollectionOrdering.Matching);
        await ( await Waiting(host) ).Should().BeEqualTo(Committed("39A").Length);
    }

    // A constraint that is checked at the end makes the commit itself fail. The database has answered then, and nobody has to find out what became
    // of the transaction. SQLite's driver gives no error a SQLSTATE, by which an answer is told from a lost connection, so its is taken for one.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Not_Push_When_The_Database_Refuses_The_Commit(bool sync)
    {
        Skip.When(Database.Kind == DatabaseKind.SqlServer, "SQL Server checks every constraint at once.");
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);
        await app.Context.Database.ExecuteSqlRawAsync(DeferredConstraint, Cancellation);
        await using var transaction = await app.Context.Database.BeginTransactionAsync(Cancellation);
        await app.Publish("39A");
        await app.Save();
        await app.Context.Database.ExecuteSqlRawAsync("INSERT INTO \"Flights\" (\"Pad\") VALUES (7)", Cancellation);

        // ReSharper disable once MethodHasAsyncOverloadWithCancellation
        if (sync) await Assert.That(transaction.Commit).Throws<DbException>();
        else await Assert.That(async () => await transaction.CommitAsync(Cancellation)).Throws<DbException>();
        await transaction.DisposeAsync();

        await Pushes(host);
        await clients.Pushed.Should().BeEmpty();
        await ( await Waiting(host) ).Should().BeEqualTo(0);
        await Logs.Of(LogLevel.Warning).Count(warning => warning.Contains("nothing says whether its transaction was committed", StringComparison.Ordinal))
                  .Should()
                  .BeEqualTo(Database.Kind == DatabaseKind.Sqlite ? 1 : 0);
    }

    // The other databases are done with a transaction whose commit they refused. SQLite leaves it open, to be put right and committed.
    [Test]
    public async Task Should_Push_When_A_Refused_Commit_Is_Put_Right()
    {
        Skip.Unless(Database.Kind == DatabaseKind.Sqlite, "Only SQLite keeps a transaction whose commit it refused.");
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);
        await app.Context.Database.ExecuteSqlRawAsync(DeferredConstraint, Cancellation);
        await using var transaction = await app.Context.Database.BeginTransactionAsync(Cancellation);
        await app.Publish("39A");
        await app.Save();
        await app.Context.Database.ExecuteSqlRawAsync("INSERT INTO \"Flights\" (\"Pad\") VALUES (7)", Cancellation);
        await Assert.That(async () => await transaction.CommitAsync(Cancellation)).Throws<DbException>();
        await Pushes(host);
        await clients.Pushed.Should().BeEmpty();

        await app.Context.Database.ExecuteSqlRawAsync("INSERT INTO \"Pads\" (\"Id\") VALUES (7)", Cancellation);
        await transaction.CommitAsync(Cancellation);

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A"]);
        await ( await Waiting(host) ).Should().BeEqualTo(1);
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
            await Fail(app.Context, failure);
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
            await Fail(app.Context, "statement");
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
                await Fail(next.Context, "statement");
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

    // The application took the row for saved, so no save writes it again, and the next one says nothing about it.
    [Test]
    public async Task Should_Not_Push_What_Was_Accepted_And_Rolled_Back_With_The_Next_Save()
    {
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);
        await app.Publish("39A");
        await using (var transaction = await app.Context.Database.BeginTransactionAsync(Cancellation))
        {
            await app.Context.SaveChangesAsync(false, Cancellation);
            app.Context.ChangeTracker.AcceptAllChanges();
            await transaction.RollbackAsync(Cancellation);
        }

        app.Context.Launches.Add(new() { Pad = "40" });
        await app.Save();

        await Pushes(host);
        await clients.Pushed.Should().BeEmpty();
        await ( await Waiting(host) ).Should().BeEqualTo(0);
    }

    // What an application does after a failure, to go on with the same DbContext.
    [Test]
    public async Task Should_Not_Push_What_Left_The_Context_Before_The_Save()
    {
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);
        await app.Publish("39A");
        app.Context.ChangeTracker.Clear();
        await app.Publish("40");

        await app.Save();

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["40"]);
        await ( await Waiting(host) ).Should().BeEqualTo(1);
    }

    // Nobody can go back to it, so what was published after it is only in doubt for the next one.
    [Test]
    public async Task Should_Push_What_Was_Published_After_A_Savepoint_That_Is_Gone()
    {
        Skip.When(Database.Kind == DatabaseKind.SqlServer, "SQL Server releases no savepoint.");
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);
        await using var transaction = await app.Context.Database.BeginTransactionAsync(Cancellation);

        await transaction.CreateSavepointAsync("first", Cancellation);
        await transaction.ReleaseSavepointAsync("first", Cancellation);
        await app.PublishOnlyToClients("39A");
        await transaction.CreateSavepointAsync("second", Cancellation);
        await app.PublishOnlyToClients("undone");
        await transaction.RollbackToSavepointAsync("second", Cancellation);
        await transaction.CommitAsync(Cancellation);

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A"]);
        await Logs.Of(LogLevel.Warning).Should().HaveSingleItem();
    }

    // Entity Framework Core reports the rollback, but not a savepoint the application made with a statement of its own. Any event can be from after
    // it then, and the rows say which are left.
    [Test]
    public async Task Should_Not_Push_What_Is_Rolled_Back_To_A_Savepoint_Nobody_Reported()
    {
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);
        app.Context.Database.AutoSavepointsEnabled = false;
        await using var transaction = await app.Context.Database.BeginTransactionAsync(Cancellation);

        await app.Publish("39A");
        await app.Save();
        await app.Context.Database.ExecuteSqlRawAsync(Database.Savepoint("pad"), Cancellation);
        await app.Publish("undone");
        await app.Save();
        await transaction.RollbackToSavepointAsync("pad", Cancellation);
        await transaction.CommitAsync(Cancellation);

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A"]);
        await ( await Waiting(host) ).Should().BeEqualTo(1);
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

    /// <summary>A table whose rows have to have a pad when the transaction ends, and not before.</summary>
    private const string DeferredConstraint =
        "CREATE TABLE \"Pads\" (\"Id\" INTEGER PRIMARY KEY); CREATE TABLE \"Flights\" (\"Pad\" INTEGER REFERENCES \"Pads\" (\"Id\") DEFERRABLE INITIALLY DEFERRED)";

    /// <summary>What is left after the commit of a transaction in which a statement failed.</summary>
    private string[] Committed(params string[] pads) => Database.FailureEndsTransaction ? [] : pads;

    /// <summary>Makes the database refuse something, and checks that it was the database that did.</summary>
    private async Task Fail(LaunchContext context, string how)
    {
        switch (how)
        {
            case "statement":
                await Assert.That(() => context.Database.ExecuteSqlRawAsync(Database.FailingStatement, Cancellation)).Throws<DbException>();
                break;
            case "cancelled query":
                using (var soon = new CancellationTokenSource(TimeSpan.FromMilliseconds(200)))
                {
                    // SqlClient says that the query failed when it was cancelled.
                    var cancelled = await Assert.That(() => context.Database.ExecuteSqlRawAsync(Database.Sleep, soon.Token)).Throws<Exception>();
                    await ( cancelled is OperationCanceledException or DbException ).Should().BeTrue();
                }

                break;
            case "save":
                context.Bookings.Add(new() { Id = 7 });
                await Assert.That(() => context.SaveChangesAsync(Cancellation)).Throws<DbUpdateException>();
                break;
            case "reading":
                // The third row fails, when the statement has begun to answer.
                await Assert.That(() => context.Database.SqlQueryRaw<int>(Database.FailingQuery).ToListAsync(Cancellation)).Throws<DbException>();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(how), how, null);
        }
    }
}
