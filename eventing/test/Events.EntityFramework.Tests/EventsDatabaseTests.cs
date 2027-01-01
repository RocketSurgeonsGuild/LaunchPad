using System.Data.Common;
using Events.EntityFramework.Tests.Sender;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;
using Rocket.Surgery.LaunchPad.Events.EntityFramework;
using Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

namespace Events.EntityFramework.Tests;

/// <summary>
///     The application doesn't start on a database the outbox and the inbox can't use, whatever its name is. SQLite can be set up to be one of each kind.
/// </summary>
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class EventsDatabaseTests(TestDatabase database) : OutboxTest(database)
{
    private const string Seen = "a query sees what another transaction has not committed yet";
    private const string Waits = "a query waits for every transaction that wrote to what it reads";

    // An application that sends, and one that only receives.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Not_Start_On_A_Database_That_Shows_What_Is_Not_Committed(bool sends)
    {
        using var host = BuildShared(new ReadUncommitted(), sends: sends);

        await Assert.That(() => host.StartAsync(Cancellation)).Throws<InvalidOperationException>().WithMessageContaining(Seen);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Not_Start_On_A_Database_Whose_Queries_Wait(bool sends)
    {
        using var host = BuildShared(null, sends: sends);

        await Assert.That(() => host.StartAsync(Cancellation)).Throws<InvalidOperationException>().WithMessageContaining(Waits);
    }

    // It is refused where it is used as well, for an application that couldn't check it when it started.
    [Test]
    public async Task Should_Not_Send_From_A_Database_That_Shows_What_Is_Not_Committed()
    {
        using var host = BuildShared(new ReadUncommitted());

        await Assert.That(() => host.Services.GetRequiredService<EventsDatabase<LaunchContext>>().EnsureAsync(Cancellation)).Throws<InvalidOperationException>().WithMessageContaining(Seen);
    }

    // A query filter would hide the row it looks for, and that looks like a database that shows nothing.
    [Test]
    public async Task Should_Not_Start_On_Such_A_Database_With_A_Query_Filter()
    {
        using var host = BuildShared(new ReadUncommitted(), services => services.ConfigureDbContext<LaunchContext>(options => options.ReplaceService<IModelCustomizer, HidesEverything>()));

        await Assert.That(() => host.StartAsync(Cancellation)).Throws<InvalidOperationException>().WithMessageContaining(Seen);
    }

    [Test]
    public async Task Should_Leave_The_Decision_To_The_Application()
    {
        using var host = BuildShared(new ReadUncommitted(), services => services.Configure<EventsDatabaseOptions>(options => options.CheckIsolation = false));

        await host.StartAsync(Cancellation);
        await host.StopAsync(Cancellation);
    }

    // As tests with a database in memory do. The sender would read the events in the application's own transaction.
    [Test]
    public async Task Should_Not_Start_When_Every_Context_Has_The_Same_Connection()
    {
        await using var connection = new SqliteConnection(ConnectionString);
        using var host = Build(new FakeSender(), services: services => services.ConfigureDbContext<LaunchContext>(options => options.UseSqlite(connection)));

        await Assert.That(() => host.StartAsync(Cancellation)).Throws<InvalidOperationException>().WithMessageContaining("every one of them has the same connection");
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Not_Start_Without_A_Relational_Database(bool sends)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Services.AddDbContext<LaunchContext>(options => options.UseInMemoryDatabase("launches").AllowManyConfigurations());
        if (sends) builder.Services.AddOutboxEvents<LaunchContext>(Application.Describe(Application.Sends<Launched>()), (_, _) => new FakeSender());
        else builder.Services.AddInboxEvent<LaunchContext, Launched>("crew", nameof(Launched));
        using var host = builder.Build();

        await Assert.That(() => host.StartAsync(Cancellation)).Throws<NotSupportedException>().WithMessageContaining(sends ? "needs a relational database" : "set Inbox = false on the event hosts");
    }

    // In Azure Functions nothing checks the inbox when the application starts.
    [Test]
    public async Task Should_Not_Handle_An_Event_Without_A_Relational_Database()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Services.AddDbContext<LaunchContext>(options => options.UseInMemoryDatabase("launches").AllowManyConfigurations());
        builder.Services.AddInboxEvent<LaunchContext, Launched>("crew", nameof(Launched)).RemoveInboxBackgroundServices();
        using var host = builder.Build();
        await host.StartAsync(Cancellation);
        await using var scope = host.Services.CreateAsyncScope();
        var runs = 0;

        await Assert.That(async () => await scope.ServiceProvider.GetRequiredService<IEventInbox<Launched>>().HandleAsync(new Delivery("1", "/"), _ => { runs++; return new(new Done()); }, Cancellation))
                    .Throws<NotSupportedException>()
                    .WithMessageContaining("set Inbox = false on the event hosts");
        await runs.Should().BeEqualTo(0);
    }

    // One lease for both: the sender of one of them would never get it, and the other one doesn't know its events.
    [Test]
    [Arguments("same", false)]
    [Arguments("other tables", true)]
    [Arguments("only receives", true)]
    public async Task Should_Not_Start_With_Two_Outboxes_In_The_Same_Tables(string how, bool starts)
    {
        using var host = Build(
            new FakeSender(),
            services: services =>
            {
                if (how == "other tables") services.AddDbContext<OwnTablesContext>(options => options.UseDatabase(DatabaseKind.Sqlite, ConnectionString));
                else services.AddDbContext<SecondContext>(options => options.UseDatabase(DatabaseKind.Sqlite, ConnectionString));
                if (how == "only receives") services.AddInboxEvent<SecondContext, Launched>("crew", nameof(Launched));
                else if (how == "same") services.AddOutboxEvents<SecondContext>(Application.Describe("Tests.SecondEvents", Application.Sends<Launched>()), (_, _) => new FakeSender());
                else services.AddOutboxEvents<OwnTablesContext>(Application.Describe("Tests.SecondEvents", Application.Sends<Launched>()), (_, _) => new FakeSender());
            }
        );
        if (how == "other tables")
        {
            await using var scope = host.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<OwnTablesContext>().GetService<IRelationalDatabaseCreator>().CreateTablesAsync(Cancellation);
        }

        if (!starts)
        {
            await Assert.That(() => host.StartAsync(Cancellation)).Throws<InvalidOperationException>().WithMessageContaining("are both in the table LaunchPadOutboxLease");
            return;
        }

        await host.StartAsync(Cancellation);
        await host.StopAsync(Cancellation);
    }

    // Their names are the same where the connection decides about the schema, as PostgreSQL's search path does.
    [Test]
    public async Task Should_Leave_Two_Outboxes_With_Tables_Of_One_Name_To_The_Application()
    {
        using var host = Build(
            new FakeSender(),
            services: services => services.AddDbContext<SecondContext>(options => options.UseDatabase(DatabaseKind.Sqlite, ConnectionString))
                                          .AddOutboxEvents<SecondContext>(Application.Describe("Tests.SecondEvents", Application.Sends<Launched>()), (_, _) => new FakeSender())
                                          .Configure<EventsDatabaseOptions>(options => options.CheckTables = false)
        );

        await host.StartAsync(Cancellation);
        await host.StopAsync(Cancellation);
    }

    // It starts all the same, and somebody has to be able to see why events wait.
    [Test]
    public async Task Should_Say_That_The_Check_Is_Still_To_Be_Done()
    {
        using var host = Build(new FakeSender(), options => options.SendInBackground = false, services => services.AddInboxEvent<LaunchContext, Launched>("crew", nameof(Launched)));
        await host.WithContext(context => context.Database.ExecuteSqlRawAsync("DROP TABLE \"LaunchPadOutboxLease\"", Cancellation));

        await host.StartAsync(Cancellation);
        await host.StopAsync(Cancellation);

        // Once for the outbox and the inbox.
        await Logs.Of(LogLevel.Warning).Single(warning => warning.Contains("It is checked before they first use it", StringComparison.Ordinal)).Should().Contain($"{typeof(LaunchContext)}").And.Contain("no such table");
        await Assert.That(() => host.Services.GetServices<IInboxCleaner>().Single().CleanAsync(Cancellation)).Throws<SqliteException>().WithMessageContaining("no such table");
    }

    // Everyone who needs it waits for the same check, and it leaves no row.
    [Test]
    public async Task Should_Check_Once_For_All()
    {
        var checks = new Inserts();
        using var host = Build(new FakeSender(), services: services => services.ConfigureDbContext<LaunchContext>(options => options.AddInterceptors(checks)));
        var check = host.Services.GetRequiredService<EventsDatabase<LaunchContext>>();

        await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => check.EnsureAsync(Cancellation)));
        await check.VerifyAsync(Cancellation);

        await checks.Count.Should().BeEqualTo(1);
        await ( await host.WithContext(context => context.Set<OutboxLease>().CountAsync(Cancellation)) ).Should().BeEqualTo(0);
    }

    // An application that only receives has no lease to check it with, so it writes a row of the inbox, which mustn't stay either.
    [Test]
    public async Task Should_Check_An_Application_That_Only_Receives()
    {
        var checks = new Inserts();
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Services.AddDbContext<LaunchContext>(options => options.UseDatabase(DatabaseKind.Sqlite, ConnectionString).AllowManyConfigurations().AddInterceptors(checks));
        builder.Services.AddInboxEvent<LaunchContext, Launched>("crew", nameof(Launched));
        using var host = builder.Build();

        await host.Services.GetRequiredService<EventsDatabase<LaunchContext>>().EnsureAsync(Cancellation);

        await checks.Count.Should().BeEqualTo(1);
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
        await ( await context.Set<InboxMessage>().CountAsync(Cancellation) ).Should().BeEqualTo(0);
        await context.Model.FindEntityType(typeof(OutboxLease)).Should().BeNull();
    }

    // A server that is busy, or has just started, takes its time for the first query. Here it would take five seconds, without waiting for them.
    [Test]
    public async Task Should_Give_A_Busy_Database_Time_For_Its_First_Query()
    {
        var reads = new Reads((read, limit, _) => read == 0 && limit < 5 ? throw new TimeoutException("The query took longer than it may.") : Task.CompletedTask);
        using var host = BuildWith(reads);

        await host.Services.GetRequiredService<EventsDatabase<LaunchContext>>().EnsureAsync(Cancellation);

        await reads.Limits.Count.Should().BeEqualTo(2);
        await reads.Limits[1].Should().BeEqualTo(2);
    }

    // Only the read that must not wait has the short limit, not the one after it that asks whether the database answers at all.
    [Test]
    public async Task Should_Try_Again_When_A_Busy_Database_Answered_Late_Once()
    {
        var reads = new Reads((read, _, _) => read == 1 ? throw new TimeoutException("The query took longer than it may.") : Task.CompletedTask);
        using var host = BuildWith(reads);

        await host.Services.GetRequiredService<EventsDatabase<LaunchContext>>().EnsureAsync(Cancellation);

        var usual = reads.Limits[0];
        await usual.Should().BeGreaterThan(2);
        await string.Join(' ', reads.Limits).Should().BeEqualTo($"{usual} 2 {usual} {usual} 2");
    }

    // SqlClient has exceptions of its own for a query that is cancelled while it runs. This takes the 15 seconds the whole check has.
    [Test]
    public async Task Should_Say_That_The_Database_Did_Not_Answer()
    {
        var reads = new Reads(
            async (_, _, token) =>
            {
                await Task.Delay(Timeout.Infinite, token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                throw new InvalidOperationException("Operation cancelled by user.");
            }
        );
        using var host = BuildWith(reads);

        await Assert.That(() => host.Services.GetRequiredService<EventsDatabase<LaunchContext>>().EnsureAsync(Cancellation)).Throws<TimeoutException>().WithMessageContaining("did not answer in 15 seconds");
    }

    // Once for each context, however many outboxes and inboxes it has and however often it is asked.
    [Test]
    public async Task Should_Warn_Once_Of_A_Database_LaunchPad_Is_Not_Tested_On()
    {
        using var host = Build(
            new FakeSender(),
            services: services =>
            {
                services.ConfigureDbContext<LaunchContext>(options => options.ReplaceService<IDatabaseProvider, Unknown>());
                services.AddInboxEvent<LaunchContext, Launched>("crew", nameof(Launched));
                services.AddDbContext<SecondContext>(options => options.UseDatabase(DatabaseKind.Sqlite, ConnectionString).ReplaceService<IDatabaseProvider, Unknown>());
                services.AddInboxEvent<SecondContext, Held>("crew", nameof(Held));
            }
        );

        await host.StartAsync(Cancellation);
        var check = host.Services.GetRequiredService<EventsDatabase<LaunchContext>>();
        await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => check.EnsureAsync(Cancellation)));
        await host.StopAsync(Cancellation);

        var warnings = Untested.ToArray();
        await warnings.Length.Should().BeEqualTo(2);
        await warnings.Count(warning => warning.Contains($"of {typeof(LaunchContext)} use Tests.Unknown,", StringComparison.Ordinal)).Should().BeEqualTo(1);
        await warnings.Count(warning => warning.Contains($"of {typeof(SecondContext)} use Tests.Unknown,", StringComparison.Ordinal)).Should().BeEqualTo(1);
    }

    // The category is in the docs, and is that of every context.
    [Test]
    public async Task Should_Leave_The_Warning_To_The_Applications_Logging()
    {
        using var host = Build(
            new FakeSender(),
            services: services => services.ConfigureDbContext<LaunchContext>(options => options.ReplaceService<IDatabaseProvider, Unknown>())
                                          .AddLogging(logging => logging.AddFilter("Rocket.Surgery.LaunchPad.Events.EntityFramework.EventsDatabase", LogLevel.None))
        );

        await host.Services.GetRequiredService<EventsDatabase<LaunchContext>>().EnsureAsync(Cancellation);

        await Untested.Should().BeEmpty();
    }

    private new IHost Build(IEventSender sender, Action<OutboxOptions>? configure = null, Action<IServiceCollection>? services = null) => base.Build(
        sender,
        configure,
        collection =>
        {
            Checked(collection);
            services?.Invoke(collection);
        }
    );

    private IHost BuildWith(IInterceptor interceptor) =>
        Build(new FakeSender(), services: services => services.ConfigureDbContext<LaunchContext>(options => options.AddInterceptors(interceptor)));

    /// <summary>All connections of an application share one cache, and with it their locks.</summary>
    private IHost BuildShared(IInterceptor? interceptor, Action<IServiceCollection>? services = null, bool sends = true)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        var shared = new SqliteConnectionStringBuilder(ConnectionString) { Cache = SqliteCacheMode.Shared }.ConnectionString;
        builder.Services.AddDbContext<LaunchContext>(options => options.UseSqlite(shared).AllowManyConfigurations().AddInterceptors(interceptor is null ? [] : [interceptor]));
        Application.ConfigureJson(builder.Services);
        if (sends) builder.Services.AddOutboxEvents<LaunchContext>(Application.Describe(Application.Sends<Launched>()), (_, _) => new FakeSender());
        else builder.Services.AddInboxEvent<LaunchContext, Launched>("crew", nameof(Launched));
        services?.Invoke(builder.Services);
        return builder.Build();
    }

    private sealed class ReadUncommitted : DbConnectionInterceptor
    {
        public override async Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA read_uncommitted = 1";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    /// <summary>Notes how long each query may take, and does something before it.</summary>
    private sealed class Reads(Func<int, int, CancellationToken, Task> before) : DbCommandInterceptor
    {
        public List<int> Limits { get; } = [];

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default
        )
        {
            // Not the statement that writes the row.
            if (eventData.CommandSource != CommandSource.LinqQuery) return result;
            Limits.Add(command.CommandTimeout);
            await before(Limits.Count - 1, command.CommandTimeout, cancellationToken);
            return result;
        }
    }

    private sealed class Inserts : SaveChangesInterceptor
    {
        private int _count;

        public int Count => _count;

        public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _count);
            return new(result);
        }
    }

    /// <summary>SQLite's provider with a name nobody knows.</summary>
    private sealed class Unknown : IDatabaseProvider
    {
        public string Name => "Tests.Unknown";

        public bool IsConfigured(IDbContextOptions options) => true;
    }

    private sealed class SecondContext(DbContextOptions<SecondContext> options) : DbContext(options);

    private sealed class OwnTablesContext(DbContextOptions<OwnTablesContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            foreach (var entity in modelBuilder.Model.GetEntityTypes()) entity.SetTableName($"Own{entity.GetTableName()}");
        }
    }
}
