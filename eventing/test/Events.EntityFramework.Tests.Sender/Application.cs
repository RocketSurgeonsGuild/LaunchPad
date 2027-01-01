using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Common;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

namespace Events.EntityFramework.Tests.Sender;

/// <summary>The application's own data, and what the test's broker received, which no transaction of the outbox covers.</summary>
public class LaunchContext(DbContextOptions<LaunchContext> options) : DbContext(options)
{
    public DbSet<Launch> Launches => Set<Launch>();

    public DbSet<Booking> Bookings => Set<Booking>();

    public DbSet<Received> Received => Set<Received>();
}

public sealed class Launch
{
    public int Id { get; init; }

    public required string Pad { get; init; }
}

/// <summary>A row whose key the application gives it, so a test can write the same one twice.</summary>
public sealed class Booking
{
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int Id { get; init; }

    public int Seats { get; init; }
}

public sealed class Received
{
    public long Id { get; init; }

    public required string EventId { get; init; }

    public required string Name { get; init; }

    public required string Json { get; init; }

    public string? TraceParent { get; init; }

    public string? TraceState { get; init; }

    public required int Process { get; init; }

    public required int Send { get; init; }
}

[Event]
public sealed partial record Launched(string Pad);

[Event]
public sealed partial record Held(string Reason);

[JsonSerializable(typeof(Launched))]
[JsonSerializable(typeof(Held))]
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
public sealed partial class LaunchJsonContext : JsonSerializerContext;

/// <summary>What the sender's process writes for the test to read.</summary>
public static class SenderOutput
{
    /// <summary>It has started and used the database, and waits to be told to send.</summary>
    public const string Ready = "ready to send";

    /// <summary>It asked for the lease, and another instance has it.</summary>
    public const string Refused = "did not get the lease";
}

/// <summary>Says when the outbox's lease was asked for in vain, which nothing in the database shows.</summary>
public sealed class LeaseWatch : DbCommandInterceptor
{
    public override ValueTask<int> NonQueryExecutedAsync(DbCommand command, CommandExecutedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        if (result == 0 && command.CommandText.Contains("LaunchPadOutboxLease", StringComparison.Ordinal)) Console.WriteLine($"{DateTime.UtcNow:HH:mm:ss.fff} {SenderOutput.Refused}");
        return new(result);
    }
}

/// <summary>The databases the outbox and the inbox run on, with the same tests.</summary>
public enum DatabaseKind
{
    PostgreSql,
    SqlServer,
    Sqlite,
}

public static class DatabaseExtensions
{
    // What a test ends a session with. The connection errors of a real failover are among those Entity Framework Core knows.
    private static readonly int[] _killed = [596];

    /// <summary>Uses a database as an application does.</summary>
    /// <param name="options">The options of the DbContext.</param>
    /// <param name="database">The kind of the database.</param>
    /// <param name="connectionString">The database, or null for the one the options have already.</param>
    /// <param name="retries">Whether to use the strategy of the provider that tries again.</param>
    public static TBuilder UseDatabase<TBuilder>(this TBuilder options, DatabaseKind database, string? connectionString = null, bool retries = false)
        where TBuilder : DbContextOptionsBuilder
    {
        options.AllowManyConfigurations();
        _ = (database, connectionString) switch
        {
            (DatabaseKind.PostgreSql, null) => options.UseNpgsql(npgsql => { if (retries) npgsql.EnableRetryOnFailure(); }),
            (DatabaseKind.PostgreSql, _) => options.UseNpgsql(connectionString, npgsql => { if (retries) npgsql.EnableRetryOnFailure(); }),
            (DatabaseKind.Sqlite, null) => options.UseSqlite(sqlite => { if (retries) sqlite.ExecutionStrategy(dependencies => new Retrying(dependencies)); }),
            (DatabaseKind.Sqlite, _) => options.UseSqlite(connectionString, sqlite => { if (retries) sqlite.ExecutionStrategy(dependencies => new Retrying(dependencies)); }),
            (_, null) => options.UseSqlServer(sqlServer => { if (retries) sqlServer.EnableRetryOnFailure(_killed); }),
            _ => options.UseSqlServer(connectionString, sqlServer => { if (retries) sqlServer.EnableRetryOnFailure(_killed); }),
        };
        return options;
    }

    /// <summary>
    ///     Leaves out the error with which Entity Framework Core finds an application that has a new configuration for each context. It counts those
    ///     of a process, and the tests have more than its twenty: every database, with and without an inbox, retries and what else a test sets.
    /// </summary>
    public static TBuilder AllowManyConfigurations<TBuilder>(this TBuilder options)
        where TBuilder : DbContextOptionsBuilder
    {
        options.ConfigureWarnings(warnings => warnings.Ignore(CoreEventId.ManyServiceProvidersCreatedWarning));
        return options;
    }

    // SQLite's provider has none, and an application can have its own.
    private sealed class Retrying(ExecutionStrategyDependencies dependencies) : ExecutionStrategy(dependencies, 6, TimeSpan.FromSeconds(1))
    {
        protected override bool ShouldRetryOn(Exception exception) => exception is TimeoutException;
    }
}

public static class Application
{
    public const string EventHost = "Tests.LaunchEvents";

    /// <summary>What the generator writes of an event host.</summary>
    public static EventHostMetadata Describe(params EventListing[] events) => Describe(EventHost, events);

    /// <summary>What the generator writes of an event host with a name of its own.</summary>
    public static EventHostMetadata Describe(string fullName, params EventListing[] events) => new(fullName.Split('.')[^1], events) { FullName = fullName };

    /// <summary>An event a host sends.</summary>
    public static EventListing Sends<TEvent>()
        where TEvent : IEvent => new() { EventType = typeof(TEvent), Name = TEvent.EventName, DocumentName = "internal" };

    /// <summary>An application whose events go to <paramref name="sender" />.</summary>
    public static HostApplicationBuilder CreateBuilder(DatabaseKind database, string connectionString, Func<IServiceProvider, IEventSender> sender)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Services.AddLogging(logging => logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning));
        builder.Services.AddDbContext<LaunchContext>(options => options.UseDatabase(database, connectionString));
        ConfigureJson(builder.Services);
        builder.Services.AddOutboxEvents<LaunchContext>(Describe(Sends<Launched>(), Sends<Held>()), (provider, _) => sender(provider));
        return builder;
    }

    /// <summary>The JSON options an application has from Foundation's joint, which these tests don't run.</summary>
    public static void ConfigureJson(IServiceCollection services) =>
        services.Configure<JsonSerializerOptions>(
            options =>
            {
                options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                options.TypeInfoResolverChain.Add(LaunchJsonContext.Default);
            }
        );
}

/// <summary>A broker that keeps what it is sent in a table, so what a killed process sent is known. It takes ten events at a time.</summary>
/// <param name="database">The kind of the database.</param>
/// <param name="connectionString">The database.</param>
/// <param name="hangAfter">The send after which it never answers, as if the process had died before it knew the event was sent.</param>
public sealed class RecordingSender(DatabaseKind database, string connectionString, int hangAfter = int.MaxValue) : IEventSender
{
    public const int EventsPerSend = 10;

    private int _sends;

    public TimeSpan MaxSendDuration => TimeSpan.FromMilliseconds(500);

    public async ValueTask<int> SendAsync(IReadOnlyList<OutgoingEvent> events, CancellationToken cancellationToken)
    {
        var send = _sends + 1;
        var sent = events.Take(EventsPerSend).ToArray();
        await using (var context = new LaunchContext(new DbContextOptionsBuilder<LaunchContext>().UseDatabase(database, connectionString).Options))
        {
            context.Received.AddRange(
                sent.Select(
                    e => new Received
                    {
                        EventId = e.Id,
                        Name = e.Name,
                        Json = System.Text.Encoding.UTF8.GetString(e.Content.Span),
                        TraceParent = e.TraceParent,
                        TraceState = e.TraceState,
                        Process = Environment.ProcessId,
                        Send = send,
                    }
                )
            );
            await context.SaveChangesAsync(cancellationToken);
        }

        // Only what was recorded counts: a send that failed is tried again, and the test waits for what the sends before the last one recorded.
        _sends = send;
        if (send >= hangAfter) await Task.Delay(Timeout.Infinite, cancellationToken);
        return sent.Length;
    }
}
