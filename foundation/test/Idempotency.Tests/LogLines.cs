using System.Collections.Concurrent;

using Microsoft.Extensions.Logging;

namespace Idempotency.Tests;

/// <summary>What was logged, a line for each entry: the level, the category and the message.</summary>
public sealed class LogLines : ILoggerProvider
{
    private readonly ConcurrentQueue<(LogLevel Level, string Category, string Message)> _lines = new();

    /// <summary>What LaunchPad logged at a level.</summary>
    public string[] Of(LogLevel level) =>
        [.. _lines.Where(line => line.Level == level && line.Category.StartsWith("Rocket.Surgery.LaunchPad", StringComparison.Ordinal)).Select(static line => line.Message)];

    /// <summary>Everything that was logged, by anyone.</summary>
    public string All => string.Join('\n', _lines.Select(static line => line.Message));

    public ILogger CreateLogger(string categoryName) => new Logger(this, categoryName);
    public void Dispose() { }

    private sealed class Logger(LogLines lines, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            lines._lines.Enqueue((logLevel, category, formatter(state, exception)));
    }
}
