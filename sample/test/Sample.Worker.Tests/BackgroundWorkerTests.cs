using Joinery.Dovetail;
using Joinery.Dovetail.Joints;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Tests;

using Sample.Core.Domain;
using Sample.Testing;

using IConfiguration = Microsoft.Extensions.Configuration.IConfiguration;

namespace Sample.Worker.Tests;

/// <summary>The worker with the services of the application, whose access rules it has to pass: nobody sends its request.</summary>
public class BackgroundWorkerTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_List_The_Rockets_As_The_Service_It_Is()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync(Cancellation);
        using var logs = new TestLogs();
        await using var provider = await Services(connection, logs);
        await using (var scope = provider.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<RocketDbContext>().Database.EnsureCreatedAsync(Cancellation);
        }

        await SampleData.CreateRocket(provider, "12345678901234", Cancellation);
        using var worker = ActivatorUtilities.CreateInstance<BackgroundWorker>(provider);

        await worker.StartAsync(Cancellation);
        await WaitUntil(() => logs.Of(LogLevel.Information).Any(static message => message.StartsWith("Rockets:", StringComparison.Ordinal)));
        await worker.StopAsync(Cancellation);

        await logs.Of(LogLevel.Information).First(static message => message.StartsWith("Rockets:", StringComparison.Ordinal))
                  .Should().StartWith("Rockets: 1,").And.Contain("12345678901234");
        await logs.Of(LogLevel.Warning).Should().BeEmpty();
    }

    private static async Task<ServiceProvider> Services(SqliteConnection connection, TestLogs logs)
    {
        var context = await DovetailContext.FromAsync(Imports.Joints(), Cancellation);
        var configuration = new ConfigurationManager();
        await configuration.ApplyConfiguration(context, Cancellation);
        context.Set<IConfiguration>(configuration);

        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddProvider(logs));
        services.AddSingleton<IConfiguration>(configuration);
        services.AddDbContextPool<RocketDbContext>(options => options.UseSqlite(connection));
        await services.ApplyService(context, Cancellation);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        while (!condition()) await Task.Delay(10, timeout.Token);
    }
}
