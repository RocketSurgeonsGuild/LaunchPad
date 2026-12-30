using System.Collections.Concurrent;
using System.Diagnostics;

using Events.EntityFramework.Tests.Sender;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Rocket.Surgery.LaunchPad.Events;

namespace Events.EntityFramework.Tests;

/// <summary>A broker in memory that does what a test says before it takes the events.</summary>
internal sealed class FakeSender(Func<IReadOnlyList<OutgoingEvent>, ValueTask<int>>? send = null) : IEventSender
{
    public ConcurrentQueue<OutgoingEvent> Sent { get; } = [];

    public IEnumerable<string> SentJson => Sent.Select(e => System.Text.Encoding.UTF8.GetString(e.Content.Span));

    public TimeSpan MaxSendDuration { get; init; } = TimeSpan.FromMilliseconds(500);

    public async ValueTask<int> SendAsync(IReadOnlyList<OutgoingEvent> events, CancellationToken cancellationToken)
    {
        var count = send is null ? events.Count : await send(events);
        foreach (var e in events.Take(count)) Sent.Enqueue(e);
        return count;
    }
}

internal static class HostExtensions
{
    public static async Task<T> WithContext<T>(this IHost host, Func<LaunchContext, Task<T>> action)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<LaunchContext>());
    }

    /// <summary>Does what a request does: saves a launch and publishes that it happened, together.</summary>
    public static async Task Launch(this IHost host, string pad, CancellationToken cancellationToken)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
        context.Launches.Add(new() { Pad = pad });
        await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched(pad), cancellationToken: cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Waits until something is so, for half a minute at most.</summary>
    public static async Task Until(Func<Task<bool>> condition, CancellationToken cancellationToken)
    {
        var start = Stopwatch.GetTimestamp();
        while (!await condition())
        {
            if (Stopwatch.GetElapsedTime(start) > TimeSpan.FromSeconds(30)) throw new TimeoutException("It did not happen in 30 seconds.");
            await Task.Delay(20, cancellationToken);
        }
    }

    public static Task Until(Func<bool> condition, CancellationToken cancellationToken) => Until(() => Task.FromResult(condition()), cancellationToken);
}
