using System.Data.Common;
using System.Diagnostics;
using Events.AzureServiceBus.Tests.Broker;
using Events.AzureServiceBus.Tests.Handlers;
using Events.Producers.ServerSentEvents.Tests.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Tests;
using Testcontainers.PostgreSql;
using TUnit.Core.Interfaces;

namespace Events.AzureServiceBus.Tests;

/// <summary>A database server in a container, or a folder of files, one for the whole run.</summary>
public abstract class DatabaseServer : IAsyncInitializer, IAsyncDisposable
{
    /// <summary>A connection string to a database that doesn't exist yet.</summary>
    public abstract string NewDatabase { get; }

    /// <summary>A database whose connections say so when their session has ended, and don't quietly begin another one.</summary>
    public virtual string NewDatabaseWithoutReconnecting => NewDatabase;

    /// <summary>How many of a database's sessions wait for a lock that another is known to have.</summary>
    public abstract Task<int> WaitingForALock(LaunchContext context, CancellationToken cancellationToken);

    /// <summary>A statement that fails and leaves nothing of the transaction to commit, and what the inbox says about it.</summary>
    public abstract (string Statement, string Reason) Failure { get; }

    /// <summary>Ends the session of a connection, as a failover does.</summary>
    public abstract Task Disconnect(DbConnection connection);

    public abstract void Use(DbContextOptionsBuilder options, string connectionString);

    public abstract Task InitializeAsync();

    public abstract ValueTask DisposeAsync();
}

public sealed class PostgreSql : DatabaseServer
{
    // Each test has a database, and so a pool, of its own: together they need more than the 100 connections PostgreSQL has by default.
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18-alpine").WithCommand("-c", "max_connections=300").Build();

    public override string NewDatabase => new Npgsql.NpgsqlConnectionStringBuilder(_container.GetConnectionString()) { Database = $"test_{Guid.NewGuid():n}" }.ConnectionString;

    public override Task<int> WaitingForALock(LaunchContext context, CancellationToken cancellationToken) =>
        context.Database.SqlQueryRaw<int>("SELECT count(*)::int AS \"Value\" FROM pg_stat_activity WHERE datname = current_database() AND wait_event_type = 'Lock'").SingleAsync(cancellationToken);

    public override (string Statement, string Reason) Failure => ("SELECT 1/0", "a statement failed in the inbox's transaction");

    public override async Task Disconnect(DbConnection connection)
    {
        await using var other = new Npgsql.NpgsqlConnection(_container.GetConnectionString());
        await other.OpenAsync();
        await using var command = other.CreateCommand();
        command.CommandText = $"SELECT pg_terminate_backend({( (Npgsql.NpgsqlConnection)connection ).ProcessID}, 10000)";
        await command.ExecuteScalarAsync();
    }

    public override void Use(DbContextOptionsBuilder options, string connectionString) => options.UseNpgsql(connectionString);

    public override Task InitializeAsync() => _container.StartAsync();

    public override ValueTask DisposeAsync() => _container.DisposeAsync();
}

public sealed class SqlServer : DatabaseServer
{
    private readonly SqlServerContainer _container = new();

    public override string NewDatabase => new SqlConnectionStringBuilder(_container.ConnectionString) { InitialCatalog = $"test_{Guid.NewGuid():n}" }.ConnectionString;

    public override string NewDatabaseWithoutReconnecting => new SqlConnectionStringBuilder(NewDatabase) { ConnectRetryCount = 0 }.ConnectionString;

    public override Task<int> WaitingForALock(LaunchContext context, CancellationToken cancellationToken) =>
        context.Database.SqlQueryRaw<int>($"SELECT COUNT(*) AS \"Value\" {SqlServerContainer.WaitingForALock}").SingleAsync(cancellationToken);

    // SQL Server goes on after most errors, such as a division by zero, but not after this one.
    public override (string Statement, string Reason) Failure => ("SELECT CAST('x' AS int)", "ended the inbox's transaction");

    public override async Task Disconnect(DbConnection connection)
    {
        await using var other = new SqlConnection(_container.ConnectionString);
        await other.OpenAsync();
        await using var command = other.CreateCommand();
        var session = ( (SqlConnection)connection ).ServerProcessId;
        // The next connection can get its number at once.
        command.CommandText = $"SELECT CONVERT(varchar(30), login_time, 126) FROM sys.dm_exec_sessions WHERE session_id = {session}";
        var login = await command.ExecuteScalarAsync();
        command.CommandText = $"KILL {session}";
        await command.ExecuteNonQueryAsync();
        // The server only begins with it, so the session could still commit.
        command.CommandText = $"SELECT COUNT(*) FROM sys.dm_exec_sessions WHERE session_id = {session} AND login_time = '{login}'";
        while (await command.ExecuteScalarAsync() is not 0) await Task.Delay(10);
        // SqlClient doesn't notice when it has nothing left to ask the server, and would give the dead connection to the next delivery.
        SqlConnection.ClearPool((SqlConnection)connection);
    }

    public override void Use(DbContextOptionsBuilder options, string connectionString) => options.UseSqlServer(connectionString);

    public override Task InitializeAsync() => _container.InitializeAsync();

    public override ValueTask DisposeAsync() => _container.DisposeAsync();
}

public sealed class Sqlite : DatabaseServer
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("launchpad-launches-");
    private readonly SqliteWriters _writers = new();

    public override string NewDatabase => new SqliteConnectionStringBuilder { DataSource = Path.Combine(_folder.FullName, $"{Guid.NewGuid():n}.db") }.ConnectionString;

    // A file doesn't say who waits for it.
    public override Task<int> WaitingForALock(LaunchContext context, CancellationToken cancellationToken) => Task.FromResult(_writers.Waiting(context.Database.GetConnectionString()!));

    // The row of the event is there twice then. SQLite ends the transaction only for a statement that says so.
    public override (string Statement, string Reason) Failure => ("INSERT OR ROLLBACK INTO \"LaunchPadInbox\" SELECT * FROM \"LaunchPadInbox\"", "ended the inbox's transaction");

    public override Task Disconnect(DbConnection connection) => throw new NotSupportedException("A file has no sessions.");

    public override void Use(DbContextOptionsBuilder options, string connectionString) => options.UseSqlite(connectionString).AddInterceptors(_writers);

    public override Task InitializeAsync() => Task.CompletedTask;

    public override ValueTask DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        _folder.Delete(true);
        return ValueTask.CompletedTask;
    }
}

/// <summary>An application with an event host, wired by its joints alone.</summary>
internal static class Application
{
    /// <summary>The topics it sends to.</summary>
    public static readonly string[] Topics = ["RocketLaunched", "countdown.held", "RocketsRetired", "MissionOutcome", "CrewAssigned"];

    /// <summary>The subscription it receives from, and its topics.</summary>
    public const string Subscription = "launch-control";

    public static readonly string[] Received = ["RocketLaunched", "countdown.held"];

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    public static async Task<IHost> Start(DatabaseServer server, string connectionString, Action<AzureServiceBusOptions>? configure = null, Action<IServiceCollection>? services = null, string? database = null)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new() { ApplicationName = "Launch.Control" });
        Configure(builder, server, database ?? server.NewDatabase, connectionString, configure);
        services?.Invoke(builder.Services);
        return await Start(await builder.ConfigureDovetail(Cancellation));
    }

    /// <summary>The same application with an endpoint that launches a rocket, and with its own clients over every client transport.</summary>
    public static async Task<WebApplication> StartWeb(DatabaseServer server, string connectionString)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = "Production", ApplicationName = "Launch.Control" });
        builder.WebHost.UseTestServer();
        Configure(builder, server, server.NewDatabase, connectionString);
        var app = await builder.ConfigureDovetail(Cancellation);
        app.MapLaunchStream();
        app.MapLaunchUpdates();
        app.MapPost(
            "/launch/{pad}",
            static (string pad, bool rollBack, LaunchContext context, IEventPublisher events, IEventPusher clients, CancellationToken cancellationToken) =>
                Launch(context, events, clients, new(Guid.NewGuid(), pad, LaunchWindow.Primary), rollBack, cancellationToken)
        );
        await Start(app);
        return app;
    }

    private static void Configure(IHostApplicationBuilder builder, DatabaseServer server, string database, string connectionString, Action<AzureServiceBusOptions>? configure = null)
    {
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.Services.AddDbContext<LaunchContext>(options => server.Use(options, database));
        builder.Services.Configure<OutboxOptions>(options => options.PollingInterval = TimeSpan.FromMilliseconds(50));
        builder.Services.Configure<AzureServiceBusOptions>(
            options =>
            {
                options.ConnectionString = connectionString;
                configure?.Invoke(options);
            }
        );
        builder.Services.AddSingleton<Handling>().AddSingleton<Holds>();
    }

    /// <summary>Adds the subscriptions it receives from.</summary>
    public static FakeServiceBus Subscribe(FakeServiceBus broker)
    {
        foreach (var topic in Received) broker.Subscribe(topic, Subscription);
        return broker;
    }

    private static async Task<IHost> Start(IHost host)
    {
        await using (var scope = host.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<LaunchContext>().Database.EnsureCreatedAsync(Cancellation);
        }

        await host.StartAsync(Cancellation);
        return host;
    }

    /// <summary>
    ///     What a request does: it launches a rocket, publishes that it did and tells its clients, in a trace of its own, which has ended when this returns.
    /// </summary>
    /// <returns>The trace the event was published in, and the span of the publish.</returns>
    public static async Task<ActivityTraceId> Launch(this IHost host, RocketLaunched launched, bool rollBack = false)
    {
        using var request = new Activity("request").SetIdFormat(ActivityIdFormat.W3C);
        request.ActivityTraceFlags = ActivityTraceFlags.Recorded;
        // Not a part of the test's own trace.
        Activity.Current = null;
        request.Start();
        request.TraceStateString = "vendor=value";
        await using var scope = host.Services.CreateAsyncScope();
        await Launch(scope.ServiceProvider.GetRequiredService<LaunchContext>(), scope.ServiceProvider.GetRequiredService<IEventPublisher>(), host.Services.GetRequiredService<IEventPusher>(), launched, rollBack, Cancellation);
        return request.TraceId;
    }

    private static async Task Launch(LaunchContext context, IEventPublisher events, IEventPusher clients, RocketLaunched launched, bool rollBack, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        context.Launches.Add(new() { Id = launched.RocketId, Pad = launched.Pad });
        await events.PublishAsync(launched, cancellationToken: cancellationToken);
        await events.PublishAsync<MissionOutcome>(new Landed(launched.Pad), cancellationToken: cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        if (rollBack)
        {
            await transaction.RollbackAsync(cancellationToken);
        }
        else
        {
            await transaction.CommitAsync(cancellationToken);
            await clients.PushAsync(launched, CancellationToken.None);
        }
    }
}
