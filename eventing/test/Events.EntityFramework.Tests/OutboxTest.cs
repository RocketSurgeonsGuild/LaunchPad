using System.Data.Common;
using System.Transactions;
using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.EntityFramework;
using Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.EntityFramework.Tests;

/// <summary>A test with a database of its own and instances of an application on it.</summary>
public abstract class OutboxTest(TestDatabase database)
{
    // A push has no test context, as it doesn't run in that of the commit.
    protected static CancellationToken Cancellation => TestContext.Current?.Execution.CancellationToken ?? CancellationToken.None;

    /// <summary>What differs between the databases.</summary>
    protected TestDatabase Database => database;

    protected string ConnectionString { get; set; } = null!;

    /// <summary>Skips a test that SQLite has nothing to do with.</summary>
    protected void SkipSqlite(string reason) => Skip.When(database.Kind == DatabaseKind.Sqlite, $"SQLite {reason}.");

    internal TestLogs Logs { get; } = new();

    /// <summary>The warnings of a database LaunchPad isn't tested on.</summary>
    protected IEnumerable<string> Untested => Logs.Of(LogLevel.Warning).Where(warning => warning.Contains("LaunchPad isn't tested on", StringComparison.Ordinal));

    [Before(Test)]
    public async Task CreateDatabase() => ConnectionString = await database.CreateDatabase(Cancellation);

    /// <summary>An instance of the application, not started: it saves events and doesn't send any.</summary>
    protected IHost Build(IEventSender sender, Action<OutboxOptions>? configure = null, Action<IServiceCollection>? services = null)
    {
        var builder = Application.CreateBuilder(database.Kind, ConnectionString, _ => sender);
        builder.Logging.AddProvider(Logs);
        builder.Services.Configure<OutboxOptions>(
            options =>
            {
                // The lease stays as long as it is by default. A short one ends between two queries of a slow machine, and no test needs that.
                options.PollingInterval = TimeSpan.FromMilliseconds(20);
                options.MaxRetryDelay = TimeSpan.FromMilliseconds(100);
                configure?.Invoke(options);
            }
        );
        database.Watch(builder.Services);
        Unchecked(builder.Services);
        services?.Invoke(builder.Services);
        return builder.Build();
    }

    /// <summary>
    ///     Leaves the check of the database out, which a test that isn't about it has no use for: it gives the database 15 seconds, and Entity Framework
    ///     Core reports an error for each read that a busy machine was too slow for, although it is tried again.
    /// </summary>
    protected static void Unchecked(IServiceCollection services) => services.Configure<EventsDatabaseOptions>(options => options.CheckIsolation = false);

    /// <summary>Has an instance check its database before it uses it, as an application does.</summary>
    protected static void Checked(IServiceCollection services) => services.Configure<EventsDatabaseOptions>(options => options.CheckIsolation = true);

    /// <summary>
    ///     Runs a statement that sleeps, and cancels it once the database is at it: before that the client may cancel it without having asked the
    ///     database for anything.
    /// </summary>
    protected async Task Interrupt(LaunchContext context, string sql)
    {
        var session = database.SessionOf(context.Database.GetDbConnection());
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);
        var statement = context.Database.ExecuteSqlRawAsync(sql, stop.Token);
        // The connection that asks is no part of a transaction around the test.
        using (new TransactionScope(TransactionScopeOption.Suppress, TransactionScopeAsyncFlowOption.Enabled))
        {
            await Wait.Until(async () => statement.IsCompleted || await database.IsAsleep(ConnectionString, session, Cancellation), Cancellation);
        }

        await stop.CancelAsync();
        // SqlClient says that the query failed when it was cancelled.
        var cancelled = await Assert.That(() => statement).Throws<Exception>();
        await ( cancelled is OperationCanceledException or DbException ).Should().BeTrue();
    }

    /// <summary>The store of an application's outbox, without the sender.</summary>
    internal static OutboxStore<LaunchContext> Store(IHost host) =>
        new(host.Services.GetRequiredService<IServiceScopeFactory>(), host.Services.GetRequiredService<EventsDatabase<LaunchContext>>(), host.Services.GetRequiredService<OutboxTables>());

    /// <summary>Waits until everything that was committed so far is pushed, which happens in the background.</summary>
    protected static Task Pushes(IHost host) => host.Services.GetRequiredService<EventPushQueue>().PushedAsync().WaitAsync(TimeSpan.FromSeconds(30), Cancellation);

    protected static Task<int> Waiting(IHost host) => host.WithContext(context => context.Set<OutboxMessage>().CountAsync(Cancellation));
}
