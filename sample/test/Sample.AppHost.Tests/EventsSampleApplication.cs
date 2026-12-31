using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;

using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;

using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Tests;

using TUnit.Core.Interfaces;

namespace Sample.AppHost.Tests;

/// <summary>The AppHost of the samples with the events sample alone, running, one for the whole run.</summary>
public sealed class EventsSampleApplication : INeedsDocker, IAsyncInitializer, IAsyncDisposable
{
    private static readonly string[] _others =
        ["restful", "classic-restful", "minimal", "graphql", "grpc", "pages", "blazor-server", "worker", "command", "blazor-wasm", "blazor-wasm-gateway"];

    private DistributedApplication? _application;

    private DistributedApplication Application => _application ?? throw new InvalidOperationException("The application has not started.");

    public async Task InitializeAsync()
    {
        // The first run on a machine pulls the images and builds the services.
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(8));
        var builder = await DistributedApplicationTestingBuilder.CreateAsync(typeof(EventsSample), timeout.Token);
        foreach (var resource in builder.Resources.Where(resource => _others.Contains(resource.Name)).ToArray()) builder.Resources.Remove(resource);

        _application = await builder.BuildAsync(timeout.Token);
        // In the order they start in: one that can't start then fails the tests at once, and doesn't leave the next waiting for it.
        string[] resources = ["postgres", "azure", "service-bus", "tracking", "launch-control"];
        try
        {
            // It returns when all of them have started, which never happens when one fails that another waits for.
            var start = _application.StartAsync(timeout.Token);
            foreach (var resource in resources)
            {
                await _application.ResourceNotifications.WaitForResourceHealthyAsync(resource, WaitBehavior.StopOnResourceUnavailable, timeout.Token);
            }

            await start;
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException($"The sample did not start.{string.Concat(await Task.WhenAll(resources.Select(Describe)))}", exception);
        }
    }

    // Its state and the end of its log.
    private async Task<string> Describe(string resource)
    {
        var state = Application.ResourceNotifications.TryGetCurrentState(resource, out var current) ? $"{current.Snapshot.State?.Text}, {current.Snapshot.HealthStatus}" : "unknown";
        var lines = new List<string>();
        await foreach (var batch in Application.Services.GetRequiredService<ResourceLoggerService>().GetAllAsync(ResourceName(resource))) lines.AddRange(batch.Select(line => line.Content));
        return $"\n\n{resource}: {state}\n{string.Join('\n', lines.TakeLast(20))}";
    }

    public HttpClient CreateClient(string service) => Application.CreateHttpClient(service, "http");

    /// <summary>What the page does: connects, and gets the events that are pushed from then on.</summary>
    public async Task<TrackingPage> OpenPage(CancellationToken cancellationToken)
    {
        var client = CreateClient("tracking");
        client.Timeout = Timeout.InfiniteTimeSpan;
        return new(client, await client.GetStreamAsync("/events/tracking", cancellationToken));
    }

    /// <summary>Presses a button of the dashboard.</summary>
    public async Task Run(string command, CancellationToken cancellationToken)
    {
        var result = await Application.ResourceCommands.ExecuteCommandAsync("launch-control", command, cancellationToken);
        if (!result.Success) throw new InvalidOperationException($"{command}: {result.Message}");
    }

    /// <summary>Waits until the log of a service has a line with a text.</summary>
    public async Task<string> WaitForLog(string service, string text, CancellationToken cancellationToken)
    {
        await foreach (var lines in Application.Services.GetRequiredService<ResourceLoggerService>().WatchAsync(ResourceName(service)).WithCancellation(cancellationToken))
        {
            foreach (var line in lines)
            {
                if (line.Content.Contains(text, StringComparison.Ordinal)) return line.Content;
            }
        }

        throw new InvalidOperationException($"The log of {service} ended without '{text}'.");
    }

    // A project has a name of its own for each instance, under which its logs are kept.
    private string ResourceName(string service) =>
        Application.ResourceNotifications.TryGetCurrentState(service, out var state) ? state.ResourceId : service;

    public async ValueTask DisposeAsync()
    {
        if (_application is { }) await _application.DisposeAsync();
    }
}

/// <summary>A browser with the page open.</summary>
public sealed class TrackingPage(HttpClient client, Stream stream) : IDisposable
{
    public async IAsyncEnumerable<Tracked> Pushes([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var item in SseParser.Create(stream).EnumerateAsync(cancellationToken))
        {
            if (item.EventType == "rocket.tracked") yield return System.Text.Json.JsonSerializer.Deserialize<Tracked>(item.Data, System.Text.Json.JsonSerializerOptions.Web)!;
        }
    }

    public async Task<IReadOnlyList<Tracked>> List(CancellationToken cancellationToken) => ( await client.GetFromJsonAsync<Tracked[]>("/api/tracks", cancellationToken) )!;

    public void Dispose()
    {
        stream.Dispose();
        client.Dispose();
    }
}

/// <summary>What the page reads of an event.</summary>
public sealed record Tracked(Guid LaunchId, string Rocket, string Station, DateTimeOffset TrackedAt);
