using System.Text.Json;
using System.Text.RegularExpressions;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.SignalR.Protocol;
using Microsoft.Extensions.DependencyInjection;

namespace Authorization.AspNetCore.Tests;

/// <summary>A browser with an open Blazor Server page, as far as the server can tell: what blazor.web.js says to it.</summary>
internal sealed partial class Session : IAsyncDisposable
{
    private readonly TaskCompletionSource<long> _events = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _rendered = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly HubConnection _connection;

    private Session(HubConnection connection)
    {
        _connection = connection;
        connection.On<long, string, string, int, long, int>("JS.BeginInvokeJS", Invoke);
        connection.On<long, byte[]>("JS.RenderBatch", Render);
        connection.On<string>("JS.Error", error => Fail(new InvalidOperationException(error)));
        connection.On<int, string>("JS.AttachComponent", (_, _) => { });
        connection.Closed += error =>
        {
            Fail(error ?? new InvalidOperationException("The session has ended."));
            return Task.CompletedTask;
        };
    }

    public static async Task<Session> Open(WebApplication app, string? user)
    {
        var html = await app.Client(user).GetStringAsync("/launches", Application.Cancellation);
        var marker = Marker().Match(html);
        if (!marker.Success) throw new InvalidOperationException($"There is no interactive component in {html}");

        // Blazor's own protocol, which nothing else can speak.
        var type = typeof(CircuitOptions).Assembly.GetType("Microsoft.AspNetCore.Components.Server.BlazorPack.BlazorPackHubProtocol", true)!;
        var protocol = (IHubProtocol)Activator.CreateInstance(type, true)!;
        var session = new Session(app.Hub("/_blazor", user, builder => builder.Services.AddSingleton(protocol)));
        await session._connection.StartAsync(Application.Cancellation);
        var id = await session._connection.InvokeAsync<string>(
            "StartCircuit",
            "http://localhost/",
            "http://localhost/launches",
            $"[{marker.Groups[1].Value}]",
            "",
            Application.Cancellation
        ) ?? throw new InvalidOperationException("The server didn't start the session.");
        await session._rendered.Task.WaitAsync(TimeSpan.FromSeconds(30), Application.Cancellation);
        return session;
    }

    /// <summary>Clicks the page's only button.</summary>
    public async Task Click()
    {
        var events = await _events.Task.WaitAsync(TimeSpan.FromSeconds(30), Application.Cancellation);
        // The first event handler of the page is number 1.
        const string Arguments = """[{"eventHandlerId":1,"eventName":"click"},{"type":"click","detail":1}]""";
        await _connection.SendAsync("BeginInvokeDotNetFromJS", "1", null, "DispatchEventAsync", events, Arguments, Application.Cancellation);
    }

    public ValueTask DisposeAsync() => _connection.DisposeAsync();

    private void Invoke(long handle, string identifier, string arguments, int resultType, long target, int callType)
    {
        if (!identifier.EndsWith("attachWebRendererInterop", StringComparison.Ordinal)) return;
        using var json = JsonDocument.Parse(arguments);
        _events.TrySetResult(json.RootElement[1].GetProperty("__dotNetObject").GetInt64());
    }

    private async Task Render(long batch, byte[] _)
    {
        await _connection.SendAsync("OnRenderCompleted", batch, null);
        _rendered.TrySetResult();
    }

    private void Fail(Exception error)
    {
        _events.TrySetException(error);
        _rendered.TrySetException(error);
    }

    [GeneratedRegex("<!--Blazor:(.*?\"type\":\"server\".*?)-->")]
    private static partial Regex Marker();
}
