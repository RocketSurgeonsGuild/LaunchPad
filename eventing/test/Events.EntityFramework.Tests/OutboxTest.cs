using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.EntityFramework;
using Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

namespace Events.EntityFramework.Tests;

/// <summary>A test with a database of its own and instances of an application on it.</summary>
public abstract class OutboxTest(TestDatabase database)
{
    // A push has no test context, as it doesn't run in that of the commit.
    protected static CancellationToken Cancellation => TestContext.Current?.Execution.CancellationToken ?? CancellationToken.None;

    /// <summary>What differs between the databases.</summary>
    protected TestDatabase Database => database;

    protected string ConnectionString { get; set; } = null!;

    /// <summary>Skips a test that SQLite has nothing to do with.</summary>
    protected void SkipSqlite(string reason) => Skip.When(database.Kind == DatabaseKind.Sqlite, $"SQLite {reason}.");

    internal TestLogs Logs { get; } = new();

    /// <summary>The warnings of a database LaunchPad isn't tested on.</summary>
    protected IEnumerable<string> Untested => Logs.Of(LogLevel.Warning).Where(warning => warning.Contains("LaunchPad isn't tested on", StringComparison.Ordinal));

    [Before(Test)]
    public async Task CreateDatabase() => ConnectionString = await database.CreateDatabase(Cancellation);

    /// <summary>An instance of the application, not started: it saves events and doesn't send any.</summary>
    protected IHost Build(IEventSender sender, Action<OutboxOptions>? configure = null, Action<IServiceCollection>? services = null)
    {
        var builder = Application.CreateBuilder(database.Kind, ConnectionString, _ => sender);
        builder.Logging.AddProvider(Logs);
        builder.Services.Configure<OutboxOptions>(
            options =>
            {
                // The lease stays as long as it is by default. A short one ends between two queries of a slow machine, and no test needs that.
                options.PollingInterval = TimeSpan.FromMilliseconds(20);
                options.MaxRetryDelay = TimeSpan.FromMilliseconds(100);
                configure?.Invoke(options);
            }
        );
        services?.Invoke(builder.Services);
        return builder.Build();
    }

    /// <summary>The store of an application's outbox, without the sender.</summary>
    internal static OutboxStore<LaunchContext> Store(IHost host) =>
        new(host.Services.GetRequiredService<IServiceScopeFactory>(), host.Services.GetRequiredService<EventsDatabase<LaunchContext>>(), host.Services.GetRequiredService<OutboxTables>());

    /// <summary>Waits until everything that was committed so far is pushed, which happens in the background.</summary>
    protected static Task Pushes(IHost host) => host.Services.GetRequiredService<EventPushQueue>().PushedAsync().WaitAsync(TimeSpan.FromSeconds(30), Cancellation);

    protected static Task<int> Waiting(IHost host) => host.WithContext(context => context.Set<OutboxMessage>().CountAsync(Cancellation));
}

/// <summary>What every logger of a test's hosts wrote.</summary>
internal sealed class TestLogs : ILoggerProvider
{
    private readonly System.Collections.Concurrent.ConcurrentQueue<(LogLevel Level, string Message, Exception? Failure)> _entries = [];

    public IEnumerable<Exception> Failures => _entries.Select(entry => entry.Failure).OfType<Exception>();

    /// <summary>The messages of a level, each with its exception, so that a test that expected none says what went wrong.</summary>
    public IEnumerable<string> Of(LogLevel level) =>
        _entries.Where(entry => entry.Level == level).Select(entry => entry.Failure is { } failure ? $"{entry.Message}{Environment.NewLine}{failure}" : entry.Message);

    public ILogger CreateLogger(string categoryName) => new Logger(_entries);

    public void Dispose() { }

    private sealed class Logger(System.Collections.Concurrent.ConcurrentQueue<(LogLevel, string, Exception?)> entries) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            entries.Enqueue((logLevel, formatter(state, exception), exception));
    }
}
