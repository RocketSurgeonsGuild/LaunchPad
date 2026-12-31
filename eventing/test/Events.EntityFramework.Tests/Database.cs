using System.Data.Common;
using Events.EntityFramework.Tests.Sender;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Rocket.Surgery.LaunchPad.Tests;
using Testcontainers.PostgreSql;
using TUnit.Core.Interfaces;

namespace Events.EntityFramework.Tests;

/// <summary>
///     A database server in a container, or a folder of files, one for the whole run, and what tests have to say in its own words. Every test has a
///     database of its own on it.
/// </summary>
public abstract class TestDatabase : IAsyncInitializer, IAsyncDisposable
{
    public abstract DatabaseKind Kind { get; }

    /// <summary>Whether a statement that fails ends the transaction, so that nothing of it is committed.</summary>
    public abstract bool FailureEndsTransaction { get; }

    /// <summary>A statement that fails.</summary>
    public virtual string FailingStatement => "SELECT 1/0";

    /// <summary>What Entity Framework Core asks the database's clock with.</summary>
    public abstract string Clock { get; }

    /// <summary>A statement that takes longer than any test waits for it.</summary>
    public abstract string Sleep { get; }

    /// <summary>A query of integers whose third row fails, when the statement has begun to answer.</summary>
    public abstract string FailingQuery { get; }

    /// <summary>What an administrator does once so that transactions can use snapshot isolation.</summary>
    public abstract string AllowSnapshots { get; }

    public abstract string Savepoint(string name);

    public abstract string RollbackToSavepoint(string name);

    public abstract string RenameTable(string from, string to);

    /// <summary>Makes every delete from a table fail, with a trigger named refuse.</summary>
    public abstract string RefuseDeletes(string table);

    public abstract string AllowDeletes(string table);

    public abstract DbConnection Connect(string connectionString);

    /// <summary>The same database, with a pool of so many connections.</summary>
    public abstract string WithConnections(string connectionString, int count);

    /// <summary>The same database, with a client that finds out by itself that its connection was lost, if it has such a setting.</summary>
    public abstract string NoticesLostConnections(string connectionString);

    /// <summary>Whether the client knows that the connection is gone.</summary>
    public virtual Task<bool> HasNoticed(DbConnection connection, DbTransaction transaction, CancellationToken cancellationToken) =>
        Task.FromResult(connection.State != System.Data.ConnectionState.Open);

    public abstract int SessionOf(DbConnection connection);

    /// <summary>Ends a session, as a failover does.</summary>
    public abstract Task Disconnect(string connectionString, int session, CancellationToken cancellationToken);

    /// <summary>Has an application say what the database doesn't, before it is built.</summary>
    public virtual void Watch(IServiceCollection services) { }

    /// <summary>A session that waits for a lock, or null. Something else is known to have it.</summary>
    public abstract Task<int?> WaitingForALock(string connectionString, CancellationToken cancellationToken);

    /// <summary>How many sessions wait for a lock.</summary>
    public abstract Task<int> CountWaitingForALock(string connectionString, CancellationToken cancellationToken);

    /// <summary>Whether a session is in the middle of a statement that sleeps.</summary>
    public abstract Task<bool> IsAsleep(string connectionString, int session, CancellationToken cancellationToken);

    /// <summary>Puts events in the inbox that were handled some time ago.</summary>
    public abstract FormattableString HandledBefore(int count, TimeSpan age, string prefix);

    /// <summary>Puts events in the outbox that the broker refused some time ago.</summary>
    public abstract FormattableString RefusedBefore(int count, TimeSpan age);

    /// <summary>Runs a query so that its answer, or one after it, has the plan the database made.</summary>
    public abstract string Explain(string query);

    /// <summary>Tells the database how many rows a table has, which it finds out by itself after a while.</summary>
    public abstract string CountRows(string table);

    /// <summary>Makes a database with the application's tables, those of the outbox and the inbox among them.</summary>
    public abstract Task<string> CreateDatabase(CancellationToken cancellationToken);

    public abstract Task InitializeAsync();

    public abstract ValueTask DisposeAsync();

    protected async Task<object?> Ask(string connectionString, string sql, CancellationToken cancellationToken)
    {
        await using var connection = Connect(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return await command.ExecuteScalarAsync(cancellationToken) is { } answer and not DBNull ? answer : null;
    }

    public sealed override string ToString() => $"{Kind}";
}

public sealed class PostgreSql : TestDatabase
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18-alpine").WithCommand("-c", "max_connections=300").Build();

    public override DatabaseKind Kind => DatabaseKind.PostgreSql;

    public override bool FailureEndsTransaction => true;

    public override string Clock => "now()";

    public override string Sleep => "SELECT pg_sleep(60)";

    public override string FailingQuery => "SELECT 10 / (3 - g) AS \"Value\" FROM generate_series(1, 3) g";

    // They always can.
    public override string AllowSnapshots => "SELECT 1";

    public override string Savepoint(string name) => $"SAVEPOINT {name}";

    public override string RollbackToSavepoint(string name) => $"ROLLBACK TO SAVEPOINT {name}";

    public override string RenameTable(string from, string to) => $"ALTER TABLE \"{from}\" RENAME TO \"{to}\"";

    public override string RefuseDeletes(string table) =>
        $"""
         CREATE FUNCTION refuse() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'no'; END $$;
         CREATE TRIGGER refuse BEFORE DELETE ON "{table}" FOR EACH ROW EXECUTE FUNCTION refuse();
         """;

    public override string AllowDeletes(string table) => $"DROP TRIGGER refuse ON \"{table}\"";

    public override DbConnection Connect(string connectionString) => new NpgsqlConnection(connectionString);

    public override string WithConnections(string connectionString, int count) => new NpgsqlConnectionStringBuilder(connectionString) { MaxPoolSize = count }.ConnectionString;

    public override string NoticesLostConnections(string connectionString) => $"{connectionString};Keepalive=1";

    public override int SessionOf(DbConnection connection) => ( (NpgsqlConnection)connection ).ProcessID;

    public override Task Disconnect(string connectionString, int session, CancellationToken cancellationToken) =>
        Ask(connectionString, $"SELECT pg_terminate_backend({session}, 10000)", cancellationToken);

    public override async Task<int?> WaitingForALock(string connectionString, CancellationToken cancellationToken) =>
        (int?)await Ask(connectionString, "SELECT pid FROM pg_stat_activity WHERE datname = current_database() AND wait_event_type = 'Lock'", cancellationToken);

    public override async Task<int> CountWaitingForALock(string connectionString, CancellationToken cancellationToken) =>
        (int)( await Ask(connectionString, "SELECT count(*)::int FROM pg_stat_activity WHERE datname = current_database() AND wait_event_type = 'Lock'", cancellationToken) )!;

    public override async Task<bool> IsAsleep(string connectionString, int session, CancellationToken cancellationToken) =>
        await Ask(connectionString, $"SELECT 1 FROM pg_stat_activity WHERE pid = {session} AND wait_event = 'PgSleep'", cancellationToken) is { };

    public override FormattableString HandledBefore(int count, TimeSpan age, string prefix) =>
        $"""
         INSERT INTO "LaunchPadInbox" ("Key", "Subscription", "EventName", "EventId", "HandledAt")
         SELECT sha256(({prefix} || i)::bytea), 's', 'n', i::text, now() - {age} FROM generate_series(1, {count}) i
         """;

    public override FormattableString RefusedBefore(int count, TimeSpan age) =>
        $"""
         INSERT INTO "LaunchPadOutbox" ("EventId", "EventHost", "EventName", "Time", "Content", "Attempts", "RefusedAt", "RefusedReason")
         SELECT 'refused ' || i, {Application.EventHost}, 'Launched', now() - {age}, ''::bytea, 1, now() - {age}, 'too large' FROM generate_series(1, {count}) i
         """;

    public override string Explain(string query) => $"EXPLAIN {query}";

    public override string CountRows(string table) => $"ANALYZE \"{table}\"";

    public override Task InitializeAsync() => _container.StartAsync();

    public override ValueTask DisposeAsync() => _container.DisposeAsync();

    public override async Task<string> CreateDatabase(CancellationToken cancellationToken)
    {
        // Connections that stay in the pools of tests that are done would add up to more than the server takes.
        var connectionString = new NpgsqlConnectionStringBuilder(_container.GetConnectionString()) { Database = $"test_{Guid.NewGuid():n}", MaxPoolSize = 20, ConnectionIdleLifetime = 5, ConnectionPruningInterval = 1 }.ConnectionString;
        using var host = Application.CreateBuilder(Kind, connectionString, _ => new FakeSender()).Build();
        await host.WithContext(context => context.Database.EnsureCreatedAsync(cancellationToken));
        return connectionString;
    }
}

public sealed class SqlServer : TestDatabase
{
    private readonly SemaphoreSlim _creating = new(1, 1);
    private readonly SqlServerContainer _container = new();
    private string _server = "";

    public override DatabaseKind Kind => DatabaseKind.SqlServer;

    public override bool FailureEndsTransaction => false;

    public override string Clock => "GETUTCDATE()";

    public override string Sleep => "WAITFOR DELAY '00:01:00'";

    public override string FailingQuery => "SELECT 10 / (3 - value) AS \"Value\" FROM GENERATE_SERIES(1, 3)";

    public override string AllowSnapshots => "ALTER DATABASE CURRENT SET ALLOW_SNAPSHOT_ISOLATION ON";

    public override string Savepoint(string name) => $"SAVE TRANSACTION {name}";

    public override string RollbackToSavepoint(string name) => $"ROLLBACK TRANSACTION {name}";

    public override string RenameTable(string from, string to) => $"EXEC sp_rename '{from}', '{to}'";

    public override string RefuseDeletes(string table) => $"CREATE TRIGGER refuse ON \"{table}\" AFTER DELETE AS THROW 50000, 'no', 1";

    public override string AllowDeletes(string table) => "DROP TRIGGER refuse";

    public override DbConnection Connect(string connectionString) => new SqlConnection(connectionString);

    public override string WithConnections(string connectionString, int count) => new SqlConnectionStringBuilder(connectionString) { MaxPoolSize = count }.ConnectionString;

    public override string NoticesLostConnections(string connectionString) => connectionString;

    public override async Task<bool> HasNoticed(DbConnection connection, DbTransaction transaction, CancellationToken cancellationToken)
    {
        if (connection.State != System.Data.ConnectionState.Open) return true;
        // Not one of Entity Framework Core's, which would find out with it.
        await using var command = connection.CreateCommand();
        (command.CommandText, command.Transaction) = ("SELECT 1", transaction);
        try
        {
            await command.ExecuteScalarAsync(cancellationToken);
        }
        catch (SqlException) { }

        return connection.State != System.Data.ConnectionState.Open;
    }

    public override int SessionOf(DbConnection connection) => ( (SqlConnection)connection ).ServerProcessId;

    public override async Task Disconnect(string connectionString, int session, CancellationToken cancellationToken)
    {
        // The next connection gets its number at once, often one of a test that runs beside this one, and has it for as long as its pool keeps it.
        var login = await Ask(connectionString, $"SELECT CONVERT(varchar(30), login_time, 126) FROM sys.dm_exec_sessions WHERE session_id = {session}", cancellationToken);
        await Ask(connectionString, $"KILL {session}", cancellationToken);
        await Wait.Until(
            async () => await Ask(connectionString, $"SELECT 1 FROM sys.dm_exec_sessions WHERE session_id = {session} AND login_time = '{login}'", cancellationToken) is null,
            cancellationToken
        );
    }

    public override async Task<int?> WaitingForALock(string connectionString, CancellationToken cancellationToken) =>
        (int?)await Ask(connectionString, $"SELECT TOP 1 CAST(request.session_id AS int) {SqlServerContainer.WaitingForALock}", cancellationToken);

    public override async Task<int> CountWaitingForALock(string connectionString, CancellationToken cancellationToken) =>
        (int)( await Ask(connectionString, $"SELECT COUNT(DISTINCT request.session_id) {SqlServerContainer.WaitingForALock}", cancellationToken) )!;

    public override async Task<bool> IsAsleep(string connectionString, int session, CancellationToken cancellationToken) =>
        await Ask(connectionString, $"SELECT 1 FROM sys.dm_exec_requests WHERE session_id = {session} AND wait_type = 'WAITFOR'", cancellationToken) is { };

    public override FormattableString HandledBefore(int count, TimeSpan age, string prefix) =>
        $"""
         INSERT INTO "LaunchPadInbox" ("Key", "Subscription", "EventName", "EventId", "HandledAt")
         SELECT HASHBYTES('SHA2_256', {prefix} + CAST(value AS nvarchar(20))), 's', 'n', CAST(value AS nvarchar(20)), DATEADD(second, {-(int)age.TotalSeconds}, SYSUTCDATETIME()) FROM GENERATE_SERIES(1, {count})
         """;

    public override FormattableString RefusedBefore(int count, TimeSpan age) =>
        $"""
         INSERT INTO "LaunchPadOutbox" ("EventId", "EventHost", "EventName", "Time", "Content", "Attempts", "RefusedAt", "RefusedReason")
         SELECT CONCAT('refused ', value), {Application.EventHost}, 'Launched', DATEADD(second, {-(int)age.TotalSeconds}, SYSUTCDATETIME()), 0x7B7D, 1, DATEADD(second, {-(int)age.TotalSeconds}, SYSUTCDATETIME()), 'too large' FROM GENERATE_SERIES(1, {count})
         """;

    public override string Explain(string query) => $"SET STATISTICS XML ON; {query}";

    public override string CountRows(string table) => $"UPDATE STATISTICS \"{table}\"";

    // A new database is a copy of the server's model, which is three times as fast as making the tables in each.
    public override async Task InitializeAsync()
    {
        await _container.InitializeAsync();
        _server = _container.ConnectionString;
        await Ask(_server, "ALTER DATABASE model SET READ_COMMITTED_SNAPSHOT ON", CancellationToken.None);
        using (var host = Application.CreateBuilder(Kind, new SqlConnectionStringBuilder(_server) { InitialCatalog = "model" }.ConnectionString, _ => new FakeSender()).Build())
        {
            await host.WithContext(context => context.Database.EnsureCreatedAsync());
        }

        // Nobody may be connected to it when it is copied.
        SqlConnection.ClearAllPools();
    }

    public override async ValueTask DisposeAsync()
    {
        await _container.DisposeAsync();
        _creating.Dispose();
    }

    // The server makes one at a time, and tests that ask for more only time out waiting.
    public override async Task<string> CreateDatabase(CancellationToken cancellationToken)
    {
        var address = new SqlConnectionStringBuilder(_server) { InitialCatalog = $"test_{Guid.NewGuid():n}", MaxPoolSize = 20 };
        await _creating.WaitAsync(cancellationToken);
        try
        {
            await Ask(_server, $"CREATE DATABASE {address.InitialCatalog}", cancellationToken);
        }
        finally
        {
            _creating.Release();
        }

        return address.ConnectionString;
    }
}

/// <summary>Files in a folder that is deleted at the end. A database has one writer at a time, and what others write waits for it.</summary>
public sealed class Sqlite : TestDatabase
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("launchpad-events-");

    public override DatabaseKind Kind => DatabaseKind.Sqlite;

    public override bool FailureEndsTransaction => false;

    // Dividing by zero is null there.
    public override string FailingStatement => "SELECT abs(-9223372036854775808)";

    public override string Clock => "strftime('%Y-%m-%d %H:%M:%f', 'now'";

    public override string Sleep => throw Without("cancels no statement that runs");

    public override string FailingQuery => "SELECT CASE WHEN value = 3 THEN abs(-9223372036854775805 - value) ELSE value END AS \"Value\" FROM json_each('[1,2,3]')";

    public override string AllowSnapshots => "SELECT 1";

    public override string Savepoint(string name) => $"SAVEPOINT {name}";

    public override string RollbackToSavepoint(string name) => $"ROLLBACK TO SAVEPOINT {name}";

    public override string RenameTable(string from, string to) => $"ALTER TABLE \"{from}\" RENAME TO \"{to}\"";

    public override string RefuseDeletes(string table) => $"CREATE TRIGGER refuse BEFORE DELETE ON \"{table}\" BEGIN SELECT RAISE(ABORT, 'no'); END";

    public override string AllowDeletes(string table) => "DROP TRIGGER refuse";

    public override DbConnection Connect(string connectionString) => new SqliteConnection(connectionString);

    // Its pool has no limit.
    public override string WithConnections(string connectionString, int count) => connectionString;

    public override string NoticesLostConnections(string connectionString) => connectionString;

    public override int SessionOf(DbConnection connection) => throw Without("has no sessions that something else can end");

    public override Task Disconnect(string connectionString, int session, CancellationToken cancellationToken) => throw Without("has no sessions that something else can end");

    public override Task<int?> WaitingForALock(string connectionString, CancellationToken cancellationToken) =>
        Task.FromResult<int?>(Writers.Waiting(connectionString) > 0 ? 0 : null);

    public override Task<int> CountWaitingForALock(string connectionString, CancellationToken cancellationToken) => Task.FromResult(Writers.Waiting(connectionString));

    public override Task<bool> IsAsleep(string connectionString, int session, CancellationToken cancellationToken) => throw Without("cancels no statement that runs");

    /// <summary>Who waits to write, as a file doesn't say it.</summary>
    internal SqliteWriters Writers { get; } = new();

    public override void Watch(IServiceCollection services) => services.ConfigureDbContext<LaunchContext>(options => options.AddInterceptors(Writers));

    public override FormattableString HandledBefore(int count, TimeSpan age, string prefix) =>
        $"""
         WITH RECURSIVE numbers (value) AS (SELECT 1 UNION ALL SELECT value + 1 FROM numbers WHERE value < {count})
         INSERT INTO "LaunchPadInbox" ("Key", "Subscription", "EventName", "EventId", "HandledAt")
         SELECT CAST({prefix} || value AS BLOB), 's', 'n', CAST(value AS TEXT), strftime('%Y-%m-%d %H:%M:%f', 'now', {$"-{(int)age.TotalSeconds} seconds"}) FROM numbers
         """;

    // Each at a time of its own, written as Entity Framework Core does: the times are compared as text. SQLite takes an index for useless when it
    // knows that most rows have the same value.
    public override FormattableString RefusedBefore(int count, TimeSpan age) =>
        $"""
         WITH RECURSIVE numbers (value) AS (SELECT 1 UNION ALL SELECT value + 1 FROM numbers WHERE value < {count})
         INSERT INTO "LaunchPadOutbox" ("EventId", "EventHost", "EventName", "Time", "Content", "Attempts", "RefusedAt", "RefusedReason")
         SELECT 'refused ' || value, {Application.EventHost}, 'Launched', strftime('%Y-%m-%d %H:%M:%f', 'now', {$"-{(int)age.TotalSeconds} seconds"}), CAST('' AS BLOB), 1, rtrim(rtrim(strftime('%Y-%m-%d %H:%M:%f', 'now', '-' || ({age.TotalSeconds} + value / 1000.0) || ' seconds'), '0'), '.'), 'too large' FROM numbers
         """;

    public override string Explain(string query) => $"EXPLAIN QUERY PLAN {query}";

    public override string CountRows(string table) => $"ANALYZE \"{table}\"";

    public override Task InitializeAsync() => Task.CompletedTask;

    public override ValueTask DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        _folder.Delete(true);
        return ValueTask.CompletedTask;
    }

    public override async Task<string> CreateDatabase(CancellationToken cancellationToken)
    {
        var connectionString = new SqliteConnectionStringBuilder { DataSource = Path.Combine(_folder.FullName, $"{Guid.NewGuid():n}.db") }.ConnectionString;
        using var host = Application.CreateBuilder(Kind, connectionString, _ => new FakeSender()).Build();
        await host.WithContext(context => context.Database.EnsureCreatedAsync(cancellationToken));
        return connectionString;
    }

    private static NotSupportedException Without(string what) => new($"SQLite {what}.");
}
