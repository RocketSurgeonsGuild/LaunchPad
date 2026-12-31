using System.Data.Common;

using Rocket.Surgery.LaunchPad.Tests;

using Testcontainers.PostgreSql;

using TUnit.Core.Interfaces;

namespace Sdk.Tests.Scaffolding;

/// <summary>PostgreSQL in a container, one for the whole run, for the applications that need a database.</summary>
public sealed class PostgreSql : INeedsDocker, IAsyncInitializer, IAsyncDisposable
{
    private readonly Lazy<PostgreSqlContainer> _container = new(static () => new PostgreSqlBuilder("postgres:18-alpine").Build());

    /// <summary>The connection string of a database, which the application creates.</summary>
    public string ConnectionString(string database) => new DbConnectionStringBuilder { ConnectionString = _container.Value.GetConnectionString(), ["Database"] = database }.ConnectionString;

    /// <summary>Runs a statement and returns its rows as text.</summary>
    public async Task<string[]> Query(string database, string sql, CancellationToken cancellationToken)
    {
        var result = await _container.Value.ExecAsync(["psql", "--username", "postgres", "--dbname", database, "--no-align", "--tuples-only", "--quiet", "--command", sql], cancellationToken);
        return result.ExitCode != 0
            ? throw new InvalidOperationException(result.Stderr)
            : result.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    public Task InitializeAsync() => _container.Value.StartAsync();

    public ValueTask DisposeAsync() => _container.IsValueCreated ? _container.Value.DisposeAsync() : default;
}
