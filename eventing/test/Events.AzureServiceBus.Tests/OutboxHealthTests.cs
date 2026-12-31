using System.Net;
using Events.AzureServiceBus.Tests.Broker;
using Events.AzureServiceBus.Tests.Handlers;
using Events.Producers.ServerSentEvents.Tests.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Rocket.Surgery.LaunchPad.AspNetCore;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

namespace Events.AzureServiceBus.Tests;

/// <summary>
///     What an application whose events don't get away answers its probes, wired by its joints alone. Its outbox is a file, and nobody sends it,
///     as in an application that leaves that to a timer.
/// </summary>
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class OutboxHealthTests(Sqlite server)
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    // It can still answer requests, and a new instance would send no more than this one.
    [Test]
    public async Task Should_Stay_Ready_While_Its_Outbox_Falls_Behind()
    {
        using var broker = new FakeServiceBus();
        // How long a measurement may take is over when this clock says so, and not when the machine is slow.
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var app = await Start(broker, time);
        await ( await Get(app, "/health/ready") ).Should().BeEqualTo((HttpStatusCode.OK, "Healthy"));

        await app.Launch(new(Guid.NewGuid(), "39A", LaunchWindow.Primary));
        await using (var scope = app.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<LaunchContext>().Set<OutboxMessage>().ExecuteUpdateAsync(set => set.SetProperty(message => message.Time, _ => DateTime.UtcNow.AddHours(-1)), Cancellation);
        }

        // The outbox is measured again.
        time.Advance(TimeSpan.FromSeconds(1));
        await ( await Get(app, "/health/ready") ).Should().BeEqualTo((HttpStatusCode.OK, "Degraded"));
        await ( await Get(app, "/health/live") ).Should().BeEqualTo((HttpStatusCode.OK, "Healthy"));
        await ( await Get(app, "/health") ).Text.Should().Contain("The event that is first in line has waited for");
    }

    private static async Task<(HttpStatusCode Status, string Text)> Get(WebApplication app, string path)
    {
        using var response = await app.GetTestClient().GetAsync(new Uri(path, UriKind.Relative), Cancellation);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(Cancellation));
    }

    private async Task<WebApplication> Start(FakeServiceBus broker, TimeProvider time)
    {
        var database = server.NewDatabase;
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = "Production", ApplicationName = "Launch.Control" });
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddDbContext<LaunchContext>(options => server.Use(options, database));
        builder.Services.AddSingleton<Handling>().AddSingleton<Holds>().AddSingleton(time);
        builder.Services.Configure<AzureServiceBusOptions>(
            options => (options.ConnectionString, options.AdministrationConnectionString, options.CreateTopics) = (broker.ConnectionString, broker.AdministrationConnectionString, true)
        );
        builder.Services.Configure<OutboxOptions>(options => (options.SendInBackground, options.MeasuringInterval) = (false, TimeSpan.FromMilliseconds(1)));
        var app = await builder.ConfigureDovetail(Cancellation);
        app.MapLaunchPadHealthChecks();
        await using (var scope = app.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<LaunchContext>().Database.EnsureCreatedAsync(Cancellation);
        }

        await app.StartAsync(Cancellation);
        return app;
    }
}
