using System.Data.Common;
using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Events.EntityFramework.Tests;

/// <summary>An execution strategy tries the work again, and its events are pushed once.</summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class PushRetryTests(TestDatabase database) : PushTest(database)
{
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

    // The row that a rollback to a savepoint took is written again, so the event isn't in doubt any more. The strategy refuses the query that would
    // find that out.
    [Test]
    public async Task Should_Push_What_Is_Saved_Again_After_A_Rollback_To_A_Savepoint()
    {
        var clients = new Clients();
        using var host = Build(clients, services => services.ConfigureDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, retries: true)));
        await using var app = new Scope(host);
        await using var transaction = await app.Context.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            var begun = await app.Context.Database.BeginTransactionAsync(Cancellation);
            await begun.CreateSavepointAsync("pad", Cancellation);
            await app.Publish("39A");
            await app.Context.SaveChangesAsync(false, Cancellation);
            await begun.RollbackToSavepointAsync("pad", Cancellation);
            await app.Save();
            return begun;
        });

        await transaction.CommitAsync(Cancellation);

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A"]);
        await ( await Waiting(host) ).Should().BeEqualTo(1);
        await Logs.Of(LogLevel.Warning).Should().BeEmpty();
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

    /// <summary>Tries again for every error of the driver, whichever number this server ends a session with.</summary>
    private sealed class RetryDriver(DbContext context) : ExecutionStrategy(context, 3, TimeSpan.FromMilliseconds(100))
    {
        protected override bool ShouldRetryOn(Exception exception) => exception is DbException;
    }
}
