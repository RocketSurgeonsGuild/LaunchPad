using System.Collections.Concurrent;

using Microsoft.Extensions.Logging;

using Serilog;
using Serilog.Core;
using Serilog.Events;
using Serilog.Extensions.Logging;
using Serilog.Formatting.Display;

namespace Rocket.Surgery.LaunchPad.Tests;

/// <summary>
///     Collects what is logged as an application with Serilog writes it. Serilog puts properties of its own on a log entry, such as its
///     <c>EventId</c>, and a placeholder of the same name shows that one and not what the message was given.
/// </summary>
internal sealed class TestLogs : ILoggerProvider, ILogEventSink
{
    private static readonly MessageTemplateTextFormatter _text = new("{Message:lj}");

    private readonly ConcurrentQueue<(LogLevel Level, string Message, Exception? Failure)> _entries = [];
    private readonly SerilogLoggerProvider _provider;

    public TestLogs() => _provider = new(new LoggerConfiguration().MinimumLevel.Verbose().WriteTo.Sink(this).CreateLogger(), dispose: true);

    public IEnumerable<Exception> Failures => _entries.Select(entry => entry.Failure).OfType<Exception>();

    /// <summary>The messages of a level, each with its exception, so that a test that expected none says what went wrong.</summary>
    public IEnumerable<string> Of(LogLevel level) =>
        _entries.Where(entry => entry.Level == level).Select(entry => entry.Failure is { } failure ? $"{entry.Message}{Environment.NewLine}{failure}" : entry.Message);

    public Microsoft.Extensions.Logging.ILogger CreateLogger(string categoryName) => _provider.CreateLogger(categoryName);

    public void Emit(LogEvent logEvent)
    {
        using var message = new StringWriter();
        _text.Format(logEvent, message);
        _entries.Enqueue((LevelConvert.ToExtensionsLevel(logEvent.Level), message.ToString(), logEvent.Exception));
    }

    public void Dispose() => _provider.Dispose();
}
