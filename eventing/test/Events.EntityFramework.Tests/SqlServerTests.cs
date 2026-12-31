using System.Collections.Concurrent;
using System.Data.Common;
using System.Transactions;
using Events.EntityFramework.Tests.Sender;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;
using Rocket.Surgery.LaunchPad.Events.EntityFramework;
using Rocket.Surgery.LaunchPad.Tests;
using IsolationLevel = System.Data.IsolationLevel;

#pragma warning disable CA2025 // Every task that uses a host is awaited before the host is disposed

namespace Events.EntityFramework.Tests;

/// <summary>What there is only on SQL Server. Everything else runs on all of the databases.</summary>
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
public class SqlServerTests(TestDatabase database) : OutboxTest(database)
{
    private const string Off = "ALTER DATABASE CURRENT SET READ_COMMITTED_SNAPSHOT OFF WITH ROLLBACK IMMEDIATE";
    private const string On = "ALTER DATABASE CURRENT SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE";
    private const string Message = "ALTER DATABASE CURRENT SET READ_COMMITTED_SNAPSHOT ON";

    // An application that sends, and one that only receives.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Not_Start_Without_Read_Committed_Snapshot(bool sends)
    {
        using var host = sends ? Build(new FakeSender(), services: Checked) : BuildReceiver(ConnectionString, services: Checked);
        await Execute(host, Off);

        await Assert.That(() => host.StartAsync(Cancellation)).Throws<InvalidOperationException>().WithMessageContaining(Message);

        await Execute(host, On);
        // That disconnected the others, and a client may find out only when it uses one of them.
        await ClearPool(host);
        await host.StartAsync(Cancellation);
        // It starts as well when it can't check.
        await Logs.Of(LogLevel.Warning).Should().BeEmpty();
        await host.StopAsync(Cancellation);
    }

    // An application's own account often reads and writes its tables and nothing more.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Know_With_Few_Rights(bool isOn)
    {
        using var admin = Build(new FakeSender());
        if (!isOn) await Execute(admin, Off);
        var (name, password) = ($"few_{Guid.NewGuid():n}", $"Aa1!{Guid.NewGuid():n}");
        // It goes with the server when the tests are done. It can't be dropped while the server still has a session of it, as it does for a moment after
        // the client is done.
        await Execute(admin, $"CREATE LOGIN {name} WITH PASSWORD = '{password}'");
        await Execute(admin, $"CREATE USER {name} FOR LOGIN {name}; ALTER ROLE db_datareader ADD MEMBER {name}; ALTER ROLE db_datawriter ADD MEMBER {name}");
        await Execute(admin, $"USE master; DENY VIEW ANY DATABASE TO {name}; DENY VIEW ANY DEFINITION TO {name}");
        var sender = new FakeSender();
        var few = new SqlConnectionStringBuilder(ConnectionString) { UserID = name, Password = password }.ConnectionString;
        using var host = Build(
            sender,
            services: services =>
            {
                Checked(services);
                services.ConfigureDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, few));
            }
        );

        if (!isOn)
        {
            await Assert.That(() => host.StartAsync(Cancellation)).Throws<InvalidOperationException>().WithMessageContaining(Message);
            return;
        }

        await host.StartAsync(Cancellation);
        await host.Launch("39A", Cancellation);
        await Wait.Until(() => !sender.Sent.IsEmpty, Cancellation);
        await host.StopAsync(Cancellation);
    }

    // It is no reason to stop the application that its database isn't there yet, and none to forget the check.
    [Test]
    public async Task Should_Check_Again_When_The_Database_Could_Not_Be_Reached()
    {
        var sender = new FakeSender();
        using var admin = Build(new FakeSender());
        await Execute(admin, Off);
        // Nothing listens there.
        var address = new SqlConnectionStringBuilder(ConnectionString) { DataSource = "127.0.0.1,1", ConnectTimeout = 1 }.ConnectionString;
        using var host = Build(
            sender,
            services: services =>
            {
                Checked(services);
                services.ConfigureDbContext<LaunchContext>(options => options.UseSqlServer(address), ServiceLifetime.Scoped);
                services.AddInboxEvent<LaunchContext, Launched>("crew", nameof(Launched));
            }
        );

        await host.StartAsync(Cancellation);
        await Wait.Until(() => Logs.Of(LogLevel.Error).Any(message => message.StartsWith("The outbox of", StringComparison.Ordinal)), Cancellation);
        await admin.Launch("39A", Cancellation);
        address = ConnectionString;

        // A delivery can wait for a check that began with the old address, and is made again then, as the broker does. That one ends with an error of
        // the client, or with one that says that nobody answered.
        Exception? refusal = null;
        await Wait.Until(
            async () =>
            {
                refusal = await Record(() => Receive(host, "1", (_, _) => Task.FromResult<Outcome>(new Done())));
                return refusal is null or InvalidOperationException;
            },
            Cancellation
        );
        await ( refusal is InvalidOperationException ).Should().BeTrue();
        await refusal!.Message.Should().Contain(Message);
        await Wait.Until(() => Logs.Failures.Any(failure => failure.Message.Contains(Message, StringComparison.Ordinal)), Cancellation);
        await sender.Sent.Should().BeEmpty();

        await Execute(admin, On);
        await Wait.Until(() => !sender.Sent.IsEmpty, Cancellation);
        await host.StopAsync(Cancellation);
    }

    // SQL Server ends the transaction for some errors. SqlClient then takes every command without one, and commits it by itself.
    [Test]
    [Arguments("SELECT CAST('x' AS int)")]
    [Arguments("SET XACT_ABORT ON; SELECT 1/0")]
    [Arguments("ROLLBACK")]
    [Arguments("ROLLBACK; BEGIN TRANSACTION")]
    // A procedure that times out, where it begins with this setting.
    [Arguments("SET XACT_ABORT ON; BEGIN TRANSACTION; WAITFOR DELAY '00:01:00'; COMMIT")]
    public async Task Should_Not_Let_The_Handler_Go_On_After_An_Error_That_Ends_The_Transaction(string sql)
    {
        using var host = BuildReceiver(ConnectionString);

        await Assert.That(
                         () => Receive(
                             host,
                             "1",
                             async (context, token) =>
                             {
                                 context.Launches.Add(new() { Pad = "before" });
                                 await context.SaveChangesAsync(token);
                                 await Run(context, sql, token);
                                 await Try(() => context.Database.ExecuteSqlRawAsync("INSERT INTO \"Launches\" (\"Pad\") VALUES ('statement')", token));
                                 context.Launches.Add(new() { Pad = "after" });
                                 await Try(() => context.SaveChangesAsync(token));
                                 // Without the savepoint, which would fail first.
                                 context.Database.AutoSavepointsEnabled = false;
                                 await Try(() => context.SaveChangesAsync(token));
                                 context.ChangeTracker.Clear();
                                 return new Done();
                             }
                         )
                     )
                    .Throws<InvalidOperationException>()
                    .WithMessageContaining("ended the inbox's transaction");

        await ( await Pads(host) ).Should().BeEmpty();
        await ( await host.WithContext(context => context.Set<InboxMessage>().CountAsync(Cancellation)) ).Should().BeEqualTo(0);
    }

    // The same without an inbox: the commit says that it failed.
    [Test]
    [Arguments("SELECT CAST('x' AS int)")]
    [Arguments("SET XACT_ABORT ON; SELECT 1/0")]
    public async Task Should_Not_Send_When_An_Error_Ended_The_Transaction(string sql)
    {
        using var host = Build(new FakeSender());
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
        await using var transaction = await context.Database.BeginTransactionAsync(Cancellation);
        await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched("39A"), cancellationToken: Cancellation);
        await context.SaveChangesAsync(Cancellation);
        await Try(() => context.Database.ExecuteSqlRawAsync(sql, Cancellation));

        await Assert.That(() => transaction.CommitAsync(Cancellation)).Throws<InvalidOperationException>();

        await ( await Waiting(host) ).Should().BeEqualTo(0);
    }

    // A procedure that times out leaves the transaction it began open inside the inbox's. SQL Server then commits nothing, and says nothing.
    [Test]
    [Arguments("BEGIN TRANSACTION")]
    [Arguments("BEGIN TRANSACTION; WAITFOR DELAY '00:01:00'; COMMIT")]
    public async Task Should_Not_Take_An_Event_For_Handled_That_A_Nested_Transaction_Keeps_From_Being_Committed(string sql)
    {
        using var host = BuildReceiver(ConnectionString);

        Task<Outcome> receive(string? statement) => Receive(
            host,
            "1",
            async (context, token) =>
            {
                context.Launches.Add(new() { Pad = "39A" });
                await context.SaveChangesAsync(token);
                if (statement is { }) await Run(context, statement, token);
                return new Done();
            }
        );

        await Assert.That(() => receive(sql)).Throws<InvalidOperationException>().WithMessageContaining("began a transaction of its own");
        await receive(null);
        await receive(null);

        await ClearPool(host);
        await ( await Pads(host) ).Should().BeEquivalentTo(["39A"]);
    }

    // The same without an inbox: the application's commit reports success, and clients must not hear of what isn't there.
    [Test]
    [Arguments("transaction")]
    [Arguments("transaction sync")]
    [Arguments("scope")]
    public async Task Should_Not_Push_What_A_Nested_Transaction_Keeps_From_Being_Committed(string how)
    {
        var pushed = new Pushed();
        using var host = Build(new FakeSender(), services: services => services.AddSingleton<IEventPusher<Launched>>(pushed));

        foreach (var nested in (bool[])[true, false])
        {
            await using var scope = host.Services.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
            using var ambient = how == "scope" ? new TransactionScope(TransactionScopeAsyncFlowOption.Enabled) : null;
            // Without this it is closed when the scope ends, and nothing can be asked on it any more.
            if (ambient is { }) await context.Database.OpenConnectionAsync(Cancellation);
            await using var transaction = ambient is null ? await context.Database.BeginTransactionAsync(Cancellation) : null;
            await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched(nested ? "lost" : "39A"), cancellationToken: Cancellation);
            await context.SaveChangesAsync(Cancellation);
            // The driver refuses a batch that ends with another count than it began with, but the transaction is open.
            if (nested) await Try(() => context.Database.ExecuteSqlRawAsync("BEGIN TRANSACTION", Cancellation));
            // ReSharper disable once MethodHasAsyncOverloadWithCancellation
            if (how == "transaction sync") transaction!.Commit();
            else if (transaction is { }) await transaction.CommitAsync(Cancellation);
            else ambient!.Complete();
        }

        await ClearPool(host);
        await ( await Waiting(host) ).Should().BeEqualTo(1);
        await Pushes(host);
        await pushed.All.Should().BeEquivalentTo(["39A"]);
    }

    // A connection keeps the level of the last transaction on it, and the application's next query can get that connection.
    [Test]
    [Arguments(IsolationLevel.Serializable, true)]
    [Arguments(IsolationLevel.Serializable, false)]
    [Arguments(IsolationLevel.Snapshot, true)]
    public async Task Should_Not_Leave_Its_Isolation_Level_On_The_Connection(IsolationLevel level, bool succeeds)
    {
        // The one connection there is says what was left on it.
        using var host = BuildReceiver(Database.WithConnections(ConnectionString, 1), level);
        await Execute(host, Database.AllowSnapshots);

        await Receive(host, "1", async (context, token) => succeeds ? await Launch("39A")(context, token) : new Retry());

        var after = await host.WithContext(context => context.Database.SqlQueryRaw<short>("SELECT transaction_isolation_level AS [Value] FROM sys.dm_exec_sessions WHERE session_id = @@SPID").SingleAsync(Cancellation));
        // Read committed.
        await after.Should().BeEqualTo((short)2);
    }

    // The clock of its queries goes in steps of a 300th of a second, and is up to two of them behind.
    [Test]
    public async Task Should_Not_End_A_Lease_Early_By_A_Step_Of_The_Clock()
    {
        using var host = Build(new FakeSender());
        var store = Store(host);
        var (holder, duration) = (Guid.NewGuid(), TimeSpan.FromMinutes(1));

        for (var i = 0; i < 100; i++)
        {
            var asked = await host.WithContext(context => context.Database.SqlQueryRaw<DateTime>("SELECT SYSUTCDATETIME() AS [Value]").SingleAsync(Cancellation));
            await store.TakeLeaseAsync(holder, duration, Cancellation);
            var ends = await host.WithContext(context => context.Set<OutboxLease>().Select(lease => lease.ExpiresAt).SingleAsync(Cancellation));

            // As much again for the clock of the one that asks for it next.
            await ( ends - asked ).Should().BeGreaterThan(duration + TimeSpan.FromMilliseconds(10));
        }
    }

    // The rows a trigger writes are counted with those of the statement.
    [Test]
    public async Task Should_Send_With_A_Trigger_On_The_Lease()
    {
        var sender = new FakeSender();
        using var host = Build(sender);
        await Execute(host, "CREATE TABLE Leases (What nvarchar(100))");
        await Execute(host, "CREATE TRIGGER audit ON \"LaunchPadOutboxLease\" AFTER INSERT, UPDATE AS INSERT Leases (What) SELECT 'lease' FROM inserted");

        await host.Launch("39A", Cancellation);
        await host.StartAsync(Cancellation);
        await Wait.Until(() => !sender.Sent.IsEmpty, Cancellation);
        await host.StopAsync(Cancellation);
    }

    // It runs for a statement that found no row too, and writes one then.
    [Test]
    public async Task Should_Not_Give_A_Lease_To_Two_Senders_With_A_Trigger_On_It()
    {
        using var host = Build(new FakeSender());
        await Execute(host, "CREATE TABLE Leases (What nvarchar(100))");
        await Execute(host, "CREATE TRIGGER audit ON \"LaunchPadOutboxLease\" AFTER UPDATE AS INSERT Leases (What) VALUES ('lease')");
        var store = Store(host);

        await ( await store.TakeLeaseAsync(Guid.NewGuid(), TimeSpan.FromMinutes(1), Cancellation) ).Should().BeTrue();
        await ( await store.TakeLeaseAsync(Guid.NewGuid(), TimeSpan.FromMinutes(1), Cancellation) ).Should().BeFalse();
    }

    // Under snapshot isolation a transaction doesn't see what was committed since it began, and may not write to it.
    [Test]
    public async Task Should_Handle_The_Event_Of_A_Snapshot_Conflict_Again()
    {
        using var host = BuildReceiver(ConnectionString, IsolationLevel.Snapshot);
        await Execute(host, "ALTER DATABASE CURRENT SET ALLOW_SNAPSHOT_ISOLATION ON");
        await host.WithContext(context => { context.Bookings.Add(new() { Id = 1 }); return context.SaveChangesAsync(Cancellation); });
        var attempts = 0;

        Task<Outcome> receive() => Receive(
            host,
            "1",
            async (context, token) =>
            {
                context.Launches.Add(new() { Pad = "39A" });
                await context.SaveChangesAsync(token);
                await context.Bookings.CountAsync(token);
                if (++attempts == 1) await host.WithContext(other => other.Bookings.ExecuteUpdateAsync(set => set.SetProperty(booking => booking.Seats, 2), token));
                await context.Bookings.ExecuteUpdateAsync(set => set.SetProperty(booking => booking.Seats, booking => booking.Seats + 1), token);
                return new Done();
            }
        );

        // Entity Framework Core suggests an execution strategy, with SQL Server's own error inside.
        var failure = await Assert.That(receive).Throws<InvalidOperationException>();
        await ( failure!.InnerException as SqlException )!.Message.Should().Contain("Snapshot isolation transaction aborted due to update conflict");
        await ( await Pads(host) ).Should().BeEmpty();
        await receive();
        await receive();

        await ( await Pads(host) ).Should().BeEquivalentTo(["39A"]);
        await ( await host.WithContext(context => context.Bookings.Select(booking => booking.Seats).SingleAsync(Cancellation)) ).Should().BeEqualTo(3);
    }

    // The columns are longer than any key can be, 900 bytes, and none of them is in one.
    [Test]
    public async Task Should_Tell_Long_Names_Apart()
    {
        var name = new string('é', 512);
        using var host = Build(new FakeSender(), services: services => services.AddInboxEvent<LaunchContext, Launched>(name, name));
        var id = new string('x', 5000);

        foreach (var (i, each) in new[] { id + "a", id + "A", id + "a ", id + "a" }.Index()) await Receive(host, each, Launch($"{i}"), new('s', 5000));

        await ( await Pads(host) ).Should().BeEquivalentTo(["0", "1", "2"]);
    }

    private IHost BuildReceiver(string address, IsolationLevel level = IsolationLevel.Unspecified, Action<IServiceCollection>? services = null)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Services.AddDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, address));
        builder.Services.AddInboxEvent<LaunchContext, Launched>("crew", nameof(Launched));
        builder.Services.Configure<InboxOptions>(options => options.IsolationLevel = level);
        Unchecked(builder.Services);
        services?.Invoke(builder.Services);
        return builder.Build();
    }

    private static Task<int> Execute(IHost host, string sql) => host.WithContext(context => context.Database.ExecuteSqlRawAsync(sql, Cancellation));

    // A statement that runs out of time is cancelled as one is that somebody cancels, but a slow machine can take that time before it begins.
    private Task Run(LaunchContext context, string sql, CancellationToken cancellationToken) =>
        sql.Contains("WAITFOR", StringComparison.Ordinal) ? Interrupt(context, sql) : Try(() => context.Database.ExecuteSqlRawAsync(sql, cancellationToken));

    // Not all of them: a test that runs beside this one can count on getting the same connection again.
    private static Task<int> ClearPool(IHost host) => host.WithContext(
        context =>
        {
            SqlConnection.ClearPool((SqlConnection)context.Database.GetDbConnection());
            return Task.FromResult(0);
        }
    );

    private static async Task Try(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception e) when (e is DbException or DbUpdateException or InvalidOperationException) { }
    }

    private static async Task<Exception?> Record(Func<Task> action)
    {
        try
        {
            await action();
            return null;
        }
        catch (Exception e)
        {
            return e;
        }
    }

    private static Func<LaunchContext, CancellationToken, Task<Outcome>> Launch(string pad) =>
        async (context, token) =>
        {
            context.Launches.Add(new() { Pad = pad });
            await context.SaveChangesAsync(token);
            return new Done();
        };

    private static async Task<Outcome> Receive(IHost host, string id, Func<LaunchContext, CancellationToken, Task<Outcome>> handler, string source = "/")
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetServices<IEventInbox<Launched, Outcome>>()
                          .Single()
                          .HandleAsync(id, source, token => new(handler(scope.ServiceProvider.GetRequiredService<LaunchContext>(), token)), Cancellation);
    }

    private static Task<List<string>> Pads(IHost host) => host.WithContext(context => context.Launches.Select(launch => launch.Pad).ToListAsync(Cancellation));

    private sealed class Pushed : IEventPusher<Launched>
    {
        public ConcurrentQueue<string> All { get; } = [];

        public ValueTask PushAsync(PublishedEvent<Launched> published, CancellationToken cancellationToken)
        {
            All.Enqueue(published.Event.Pad);
            return ValueTask.CompletedTask;
        }
    }
}
