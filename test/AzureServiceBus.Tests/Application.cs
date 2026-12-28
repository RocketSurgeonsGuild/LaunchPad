using System.Diagnostics;

using AzureServiceBus.Tests.Handlers;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events;

using ServerSentEvents.Tests.Contracts;

using Testcontainers.PostgreSql;

using TUnit.Core.Interfaces;

namespace AzureServiceBus.Tests;

/// <summary>PostgreSQL in a container, one for the whole run.</summary>
public sealed class PostgreSql : IAsyncInitializer, IAsyncDisposable
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18-alpine").Build();

    /// <summary>A connection string to a database that doesn't exist yet.</summary>
    public string NewDatabase => new Npgsql.NpgsqlConnectionStringBuilder(_container.GetConnectionString()) { Database = $"test_{Guid.NewGuid():n}" }.ConnectionString;

    public Task InitializeAsync() => _container.StartAsync();

    public ValueTask DisposeAsync() => _container.DisposeAsync();
}

/// <summary>An application with an event host, wired by its joints alone.</summary>
internal static class Application
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    public static async Task<IHost> Start(PostgreSql postgreSql, string connectionString, string administrationConnectionString, Action<AzureServiceBusOptions>? configure = null)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new() { ApplicationName = "Launch.Control" });
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        var database = postgreSql.NewDatabase;
        builder.Services.AddDbContext<LaunchContext>(options => options.UseNpgsql(database));
        builder.Services.Configure<OutboxOptions>(options => options.PollingInterval = TimeSpan.FromMilliseconds(50));
        builder.Services.Configure<AzureServiceBusOptions>(
            options =>
            {
                options.ConnectionString = connectionString;
                options.AdministrationConnectionString = administrationConnectionString;
                options.CreateTopics = true;
                configure?.Invoke(options);
            }
        );
        builder.Services.AddSingleton<Handling>().AddSingleton<Inbox>();
        var host = await builder.ConfigureDovetail(Cancellation);
        await using (var scope = host.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<LaunchContext>().Database.EnsureCreatedAsync(Cancellation);
        }

        await host.StartAsync(Cancellation);
        return host;
    }

    /// <summary>
    ///     What a request does: it launches a rocket and publishes that it did, in a trace of its own, which has ended when this returns.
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
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
        await using var transaction = await context.Database.BeginTransactionAsync(Cancellation);
        context.Launches.Add(new() { Id = launched.RocketId, Pad = launched.Pad });
        var publisher = scope.ServiceProvider.GetRequiredService<IEventPublisher>();
        await publisher.PublishAsync(launched, Cancellation);
        await publisher.PublishAsync<MissionOutcome>(new Landed(launched.Pad), Cancellation);
        await context.SaveChangesAsync(Cancellation);
        if (rollBack)
        {
            await transaction.RollbackAsync(Cancellation);
        }
        else
        {
            await transaction.CommitAsync(Cancellation);
        }

        return request.TraceId;
    }
}
