using EntityFramework.Events.Tests.Sender;

using Npgsql;

using Testcontainers.PostgreSql;

using TUnit.Core.Interfaces;

namespace EntityFramework.Events.Tests;

/// <summary>PostgreSQL in a container, one for the whole run. Every test has a database of its own on it.</summary>
public sealed class PostgreSql : IAsyncInitializer, IAsyncDisposable
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18-alpine").WithCommand("-c", "max_connections=300").Build();

    public Task InitializeAsync() => _container.StartAsync();

    public ValueTask DisposeAsync() => _container.DisposeAsync();

    /// <summary>Makes a database with the application's tables, those of the outbox among them.</summary>
    public async Task<string> CreateDatabase(CancellationToken cancellationToken)
    {

        var connectionString = new NpgsqlConnectionStringBuilder(_container.GetConnectionString()) { Database = $"test_{Guid.NewGuid():n}", MaxPoolSize = 20 }.ConnectionString;
        using var host = Application.CreateBuilder(connectionString, _ => new FakeSender()).Build();
        await host.WithContext(context => context.Database.EnsureCreatedAsync(cancellationToken));
        return connectionString;
    }
}
