using System.Collections.Concurrent;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Serilog;
using Serilog.Core;
using Serilog.Events;
using Serilog.Extensions.Logging;
using Serilog.Formatting.Display;

using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace Rocket.Surgery.LaunchPad.Tests;

/// <summary>
///     What every logger of a test's hosts and services wrote, as an application with Serilog writes it. Serilog puts properties of its own on a
///     log entry, such as its <c>EventId</c>, and a placeholder of the same name shows that one and not what the message was given.
/// </summary>
internal sealed class TestLogs : ILoggerProvider, ILogEventSink
{
    private static readonly MessageTemplateTextFormatter _text = new("{Message:lj}");

    private readonly SerilogLoggerProvider _provider;

    public TestLogs() => _provider = new(new LoggerConfiguration().MinimumLevel.Verbose().WriteTo.Sink(this).CreateLogger());

    /// <summary>Everything, in the order it was written.</summary>
    public ConcurrentQueue<TestLog> Entries { get; } = [];

    /// <summary>The errors, each with its exception.</summary>
    public IReadOnlyList<TestLog> Errors => [.. Entries.Where(entry => entry.Level == LogLevel.Error)];

    /// <summary>The messages of LaunchPad's own warnings and errors.</summary>
    public IReadOnlyList<string> Warnings =>
        [.. Entries.Where(entry => entry.Level >= LogLevel.Warning && entry.Category.StartsWith("Rocket.Surgery.LaunchPad", StringComparison.Ordinal)).Select(entry => entry.Message)];

    /// <summary>Every exception, whatever the level of its message.</summary>
    public IEnumerable<Exception> Failures => Entries.Select(entry => entry.Exception).OfType<Exception>();

    /// <summary>The messages of a level.</summary>
    public IEnumerable<string> Messages(LogLevel level) => Entries.Where(entry => entry.Level == level).Select(entry => entry.Message);

    /// <summary>The messages of a level, each with its exception, so that a test that expected none says what went wrong.</summary>
    public IEnumerable<string> Of(LogLevel level) =>
        Entries.Where(entry => entry.Level == level).Select(entry => entry.Exception is { } exception ? $"{entry.Message}{Environment.NewLine}{exception}" : entry.Message);

    /// <summary>Adds this to the logging of an application.</summary>
    public void AddTo(IServiceCollection services) => services.AddLogging(logging => logging.AddProvider(this));

    /// <summary>A logger for a class that is made without services.</summary>
    public ILogger<T> For<T>() => new LoggerFactory([this]).CreateLogger<T>();

    public ILogger CreateLogger(string categoryName) => _provider.CreateLogger(categoryName);

    public void Emit(LogEvent logEvent)
    {
        using var message = new StringWriter();
        _text.Format(logEvent, message);
        var category = logEvent.Properties.GetValueOrDefault(Constants.SourceContextPropertyName) is ScalarValue { Value: string name } ? name : "";
        Entries.Enqueue(new(LevelConvert.ToExtensionsLevel(logEvent.Level), category, message.ToString(), logEvent.Exception));
    }

    public void Dispose() => _provider.Dispose();
}

/// <summary>One entry of a log.</summary>
internal sealed record TestLog(LogLevel Level, string Category, string Message, Exception? Exception);
