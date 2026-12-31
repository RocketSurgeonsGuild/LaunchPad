using Alba;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.AspNetCore.Testing;

namespace Sample.Testing;

/// <summary>An empty database of a sample application in memory, made when its host starts and again when it is reset.</summary>
public sealed class SqliteExtension<TDbContext> : IResettableAlbaExtension where TDbContext : DbContext
{
    private readonly SqliteConnection _connection;

    public SqliteExtension() => _connection = new("DataSource=:memory:");

    public void Reset(IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        _connection.Close();
        _connection.Open();
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();
        dbContext.Database.EnsureCreated();
    }

    public async ValueTask ResetAsync(IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        await _connection.CloseAsync();
        await _connection.OpenAsync();
        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
    }

    public void Dispose() => _connection.Dispose();

    public ValueTask DisposeAsync() => _connection.DisposeAsync();

    public async Task Start(IAlbaHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        await ResetAsync(host.Services);
    }

    public void Configure(IAlbaHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder
           .ConfigureServices(
                services =>
                {
                    services.AddDbContextPool<TDbContext>(
                        z => z
                            .EnableDetailedErrors()
                            .EnableSensitiveDataLogging()
                            .EnableThreadSafetyChecks()
                            .EnableServiceProviderCaching(false)
                            .UseSqlite(_connection)
                    );
                }
            );
    }
}
