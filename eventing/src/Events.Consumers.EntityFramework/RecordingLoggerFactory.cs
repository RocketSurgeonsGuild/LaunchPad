using System.Runtime.CompilerServices;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;

/// <summary>
///     The logs of a context with an inbox. That the row of an event is there already is how the inbox finds out that another copy of it was
///     handled, but Entity Framework Core logs two errors for it. While the inbox writes the row they are debug messages. If it failed for
///     another reason the exception is thrown, and logged with the delivery.
/// </summary>
internal sealed class RecordingLoggerFactory(ILoggerFactory factory) : ILoggerFactory
{
    // One for each factory, as Entity Framework Core keeps what it makes of one, and the options of a context are made again and again.
    private static readonly ConditionalWeakTable<ILoggerFactory, RecordingLoggerFactory> _factories = [];

    private static readonly AsyncLocal<bool> _isRecording = new();

    /// <summary>Puts it over the loggers the application gave the context, or over its own.</summary>
    public static void Use(IServiceProvider services, DbContextOptionsBuilder options)
    {
        var factory = options.Options.FindExtension<CoreOptionsExtension>()?.LoggerFactory ?? services.GetService<ILoggerFactory>();
        if (factory is { } and not RecordingLoggerFactory) options.UseLoggerFactory(_factories.GetValue(factory, static inner => new(inner)));
    }

    /// <summary>Says that the row of an event is written, until the caller's method ends.</summary>
    public static void Begin() => _isRecording.Value = true;

    public ILogger CreateLogger(string categoryName) => new Logger(factory.CreateLogger(categoryName));

    public void AddProvider(ILoggerProvider provider) => factory.AddProvider(provider);

    // It belongs to the application.
    public void Dispose() { }

    private sealed class Logger(ILogger logger) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => logger.BeginScope(state);

        public bool IsEnabled(LogLevel logLevel) => logger.IsEnabled(logLevel);

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var isExpected = _isRecording.Value && logLevel > LogLevel.Debug && ( eventId == RelationalEventId.CommandError || eventId == CoreEventId.SaveChangesFailed );
            logger.Log(isExpected ? LogLevel.Debug : logLevel, eventId, state, exception, formatter);
        }
    }
}
