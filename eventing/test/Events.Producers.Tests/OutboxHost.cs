using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Events;

namespace Events.Producers.Tests;

/// <summary>An instance of an application whose only outbox is in memory.</summary>
internal static class OutboxHost
{
    public const string EventHost = "Tests.LaunchEvents";

    /// <summary>The events the instance knows.</summary>
    public static readonly string[] Known = ["Launched", "Held"];

    public static IHost Build(MemoryOutbox outbox, IEventSender broker, MemoryLogs? logs = null, Action<OutboxOptions>? configure = null)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        if (logs is { }) builder.Logging.AddProvider(logs);
        builder.Services.Configure<OutboxOptions>(
            options =>
            {
                options.PollingInterval = TimeSpan.FromMilliseconds(10);
                options.MaxRetryDelay = TimeSpan.FromMilliseconds(50);
                configure?.Invoke(options);
            }
        );
        builder.Services.TryAddOutbox("launches", _ => outbox);
        foreach (var name in Known) builder.Services.TryAddOutboxRoute("launches", new(EventHost, name), _ => broker);
        return builder.Build();
    }

    public static IOutboxSender Sender(this IHost host) => host.Services.GetServices<IOutboxSender>().Single();

    /// <summary>Waits until something is so, for half a minute at most.</summary>
    public static async Task Until(Func<bool> condition, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(30));
        while (!condition()) await Task.Delay(10, limit.Token);
    }
}
