using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace Rocket.Surgery.LaunchPad.Testing;

/// <summary>
///     What a Serilog logger writes for a value.
/// </summary>
internal static class SerilogRendering
{
    /// <summary>
    ///     Writes one event with <paramref name="value" /> destructured after <paramref name="configure" /> ran, and returns what it rendered as.
    /// </summary>
    public static string RenderDestructured(Action<LoggerConfiguration> configure, object value)
    {
        var sink = new CollectingSink();
        var configuration = new LoggerConfiguration().WriteTo.Sink(sink);
        configure(configuration);
        using var logger = configuration.CreateLogger();
        logger.Information("Value {@Value}", value);
        return sink.Events.Single().RenderMessage();
    }

    private sealed class CollectingSink : ILogEventSink
    {
        public List<LogEvent> Events { get; } = [];

        public void Emit(LogEvent logEvent) => Events.Add(logEvent);
    }
}
