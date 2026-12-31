using System.Transactions;
using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Events.EntityFramework.Tests;

/// <summary>Whose commit events wait for: that of a transaction contexts share, one begun elsewhere, one around them, and never the next one on the same objects.</summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class PushTransactionTests(TestDatabase database) : PushTest(database)
{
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

    // What the context saves goes with the transaction it is enlisted in, whichever one is around it, so that is the one an event waits for.
    [Test]
    public async Task Should_Wait_For_The_Transaction_The_Context_Is_Enlisted_In_Inside_Another()
    {
        SkipSqlite("has no support for System.Transactions");
        var clients = new Clients();
        using var host = Build(clients);
        await using var app = new Scope(host);
        using var transaction = new CommittableTransaction();
        await app.Context.Database.OpenConnectionAsync(Cancellation);
        app.Context.Database.EnlistTransaction(transaction);

        using (var around = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
        {
            await app.PublishOnlyToClients("39A");
            around.Complete();
        }

        await Pushes(host);
        await clients.Pushed.Should().BeEmpty();
        transaction.Commit();
        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A"]);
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
}
