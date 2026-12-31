using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Connections.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Tests;

namespace Events.Producers.SignalR.Tests;

/// <summary>
///     SignalR's look at each of its connections, in which it closes those whose sign-in has expired. It looks once a second, and by the real
///     clock. A test holds it up until its clients are connected, so it doesn't matter how long that takes.
/// </summary>
internal sealed class Scan : IAsyncDisposable
{
    private const string Route = "/scan";

    private readonly TaskCompletionSource _held = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly ManualResetEventSlim _open = new();
    private HubConnection? _connection;
    private int _passes;

    public static void Add(WebApplicationBuilder builder) => builder.Services.AddSingleton<Scan>();

    public static void Map(WebApplication app) => app.MapHub<PassedHub>(Route);

    /// <summary>Holds it up, from when this returns until <see cref="GoOn" />.</summary>
    public static async Task<Scan> Hold(WebApplication app)
    {
        var scan = app.Services.GetRequiredService<Scan>();
        scan._connection = app.Client(Route);
        await scan._connection.StartAsync(TestContext.Current!.Execution.CancellationToken);
        await scan._held.Task.WaitAsync(Wait.Limit, TestContext.Current!.Execution.CancellationToken);
        return scan;
    }

    public void GoOn() => _open.Set();

    /// <summary>Returns once it has looked at every connection there is now.</summary>
    public Task Completed()
    {
        // Between two passes of the same connection it comes by each of the others.
        var passes = Volatile.Read(ref _passes) + 2;
        return Wait.Until(() => Volatile.Read(ref _passes) >= passes, TestContext.Current!.Execution.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        GoOn();
        if (_connection is { }) await _connection.DisposeAsync();
    }

    private void Pass()
    {
        Interlocked.Increment(ref _passes);
        _held.TrySetResult();
        _open.Wait();
    }

    /// <summary>The hub of the connection it is held up at.</summary>
    private sealed class PassedHub(Scan scan) : Hub
    {
        public override Task OnConnectedAsync()
        {
            Context.Features.GetRequiredFeature<IConnectionHeartbeatFeature>().OnHeartbeat(static scan => ( (Scan)scan ).Pass(), scan);
            return Task.CompletedTask;
        }
    }
}
