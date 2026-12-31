using System.Collections.Concurrent;
using System.Data.Common;
using System.Diagnostics;
using System.Transactions;
using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;
using Rocket.Surgery.LaunchPad.Events.EntityFramework;

#pragma warning disable CA2025 // Every task that uses a host is awaited before the host is disposed

namespace Events.EntityFramework.Tests;

/// <summary>
///     An event is recorded with the changes of its handler, and handled once. <c>InboxHostTests</c> of <c>Events.AzureServiceBus.Tests</c> proves the
///     same through a broker, the mediator and two applications.
/// </summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class InboxTests(TestDatabase database) : OutboxTest(database)
{
    private const string Control = "launch-control";
    private const string Source = "/Mission.Control";

    private const string AbortedMessage = "a statement failed in the inbox's transaction";

    [Test]
    public async Task Should_Skip_An_Event_That_Was_Handled()
    {
        using var host = Build();

        await ( await Receive(host, "1", Launch("39A")) ).Value.Should().BeEqualTo(new Done());
        await ( await Receive(host, "1", Launch("again")) ).Value.Should().BeEqualTo(new Done());
        await ( await Receive(host, "2", Launch("40")) ).Value.Should().BeEqualTo(new Done());

        await ( await Pads(host) ).Should().BeEquivalentTo(["39A", "40"]);
        var rows = await host.WithContext(context => context.Set<InboxMessage>().OrderBy(row => row.EventId).ToListAsync(Cancellation));
        await rows.Select(row => $"{row.Subscription} {row.EventName} {row.Source} {row.EventId}").Should().BeEquivalentTo([$"{Control} Launched {Source} 1", $"{Control} Launched {Source} 2"]);
        await ( DateTime.UtcNow - rows[0].HandledAt ).Should().BeLessThan(TimeSpan.FromMinutes(1));
        await Logs.Of(LogLevel.Information).Single(message => message.Contains("handled before")).Should().BeEqualTo($"Launched (1 of {Source}) from {Control} was handled before, so this delivery is skipped");
    }

    [Test]
    public async Task Should_Take_The_Times_Of_An_Event_From_The_Application()
    {
        var time = new FakeTimeProvider(new(2031, 4, 12, 6, 7, 0, TimeSpan.Zero));
        using var host = Build(services => services.AddSingleton<TimeProvider>(time));
        await Receive(host, "1", Launch("39A"));
        await ( await host.WithContext(context => context.Set<InboxMessage>().Select(row => row.HandledAt).SingleAsync(Cancellation)) ).Should().BeEqualTo(time.GetUtcNow().UtcDateTime);

        var cleaner = host.Services.GetServices<IInboxCleaner>().Single();
        time.Advance(new InboxOptions().Retention);
        await cleaner.CleanAsync(Cancellation);
        await ( await Handled(host) ).Should().BeEqualTo(1);
        time.Advance(TimeSpan.FromSeconds(1));
        await cleaner.CleanAsync(Cancellation);
        await ( await Handled(host) ).Should().BeEqualTo(0);
    }

    // The answers are no exceptions, so nothing but the inbox would roll them back.
    [Test]
    [Arguments("retry")]
    [Arguments("reject")]
    [Arguments("nothing")]
    [Arguments("throw")]
    [Arguments("cancel")]
    public async Task Should_Record_Nothing_Unless_The_Handler_Is_Done(string how)
    {
        using var host = Build();
        Outcome answer = how switch { "retry" => new Retry { Reason = "wet" }, "reject" => new Reject("No such pad"), _ => default };

        Task<Outcome> receive() => Receive(
            host,
            "1",
            async (context, token) =>
            {
                await Launch("39A")(context, token);
                return how switch { "throw" => throw new TimeoutException("The pad is away."), "cancel" => throw new OperationCanceledException(), _ => answer };
            }
        );

        switch (how)
        {
            case "throw":
                await Assert.That(receive).Throws<TimeoutException>().WithMessage("The pad is away.");
                break;
            case "cancel":
                await Assert.That(receive).Throws<OperationCanceledException>();
                break;
            default:
                await ( await receive() ).Value.Should().BeEqualTo(answer.Value);
                break;
        }

        await ( await Pads(host) ).Should().BeEmpty();
        await ( await Handled(host) ).Should().BeEqualTo(0);
        // It can be handled the next time.
        await Receive(host, "1", Launch("40"));
        await ( await Pads(host) ).Should().BeEquivalentTo(["40"]);
    }

    // An ID is unique for a source, and one the broker made up for a subscription of an event.
    [Test]
    public async Task Should_Tell_Events_Apart()
    {
        using var host = Build(services => services.AddInboxEvent<LaunchContext, Launched>("audit", nameof(Launched)));
        var longest = new string('x', 10_000);
        (string Id, string? Source, string Subscription)[] events =
        [
            ("1", Source, Control), ("1", Source, "audit"), ("1", null, Control), ("1", "", Control), ("1", "/mission.control", Control), ("a", Source, Control), ("A", Source, Control),
            // The same letters in other places.
            ("b", $"{Source}a", Control), ("ab", Source, Control),
            // More than an index of PostgreSQL takes, and a character its text can't have.
            (longest, longest, Control), ($"{longest}y", longest, Control), ("n\0", Source, Control), ("n\uFFFD", Source, Control),
        ];

        for (var i = 0; i < events.Length; i++) await Receive(host, events[i].Id, Launch($"{i}"), events[i].Source, events[i].Subscription);
        for (var i = 0; i < events.Length; i++) await Receive(host, events[i].Id, Launch($"again {i}"), events[i].Source, events[i].Subscription);
        // Another event of the same subscription.
        await Receive<Held>(host, "1", Launch("held"));

        await ( await Pads(host) ).Should().BeEquivalentTo([.. Enumerable.Range(0, events.Length).Select(i => $"{i}"), "held"]);
    }

    // The second copy waits for what becomes of the first one, in another instance of the application.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Handle_One_Of_Two_Copies_Delivered_At_Once(bool succeeds)
    {
        using var first = Build();
        using var second = Build();
        var (running, finish) = (new TaskCompletionSource(), new TaskCompletionSource());
        var handled = 0;

        var one = Receive(
            first,
            "1",
            async (context, token) =>
            {
                await Launch("first")(context, token);
                running.SetResult();
                await finish.Task;
                return succeeds ? new Done() : new Retry();
            }
        );
        await running.Task;
        var other = Receive(
            second,
            "1",
            (context, token) =>
            {
                handled++;
                return Launch("second")(context, token);
            }
        );
        // It is waiting for the first one's row by then.
        await HostExtensions.Until(async () => await Database.WaitingForALock(ConnectionString, Cancellation) is { }, Cancellation);
        await handled.Should().BeEqualTo(0);
        finish.SetResult();

        await one;
        await ( await other ).Value.Should().BeEqualTo(new Done());
        await handled.Should().BeEqualTo(succeeds ? 0 : 1);
        await ( await Pads(first) ).Should().BeEquivalentTo([succeeds ? "first" : "second"]);
        await ( await Handled(first) ).Should().BeEqualTo(1);
        // Nothing went wrong, so nobody should be told that something did.
        await Logs.Of(LogLevel.Error).Should().BeEmpty();
    }

    // Only the row of the inbox is one that may be there already.
    [Test]
    public async Task Should_Log_That_A_Handler_Could_Not_Save()
    {
        using var host = Build();
        await Receive(host, "1", Launch("39A"));
        var taken = await host.WithContext(context => context.Launches.Select(launch => launch.Id).SingleAsync(Cancellation));

        await Assert.That(
                         () => Receive(
                             host,
                             "2",
                             async (context, token) =>
                             {
                                 context.Launches.Add(new() { Id = taken, Pad = "40" });
                                 await context.SaveChangesAsync(token);
                                 return new Done();
                             }
                         )
                     )
                    .Throws<DbUpdateException>();

        await Logs.Of(LogLevel.Error).Any(message => message.StartsWith("An exception occurred in the database while saving changes", StringComparison.Ordinal)).Should().BeTrue();
    }

    // Many copies of many events.
    [Test]
    [Arguments(System.Data.IsolationLevel.Unspecified)]
    [Arguments(System.Data.IsolationLevel.Serializable)]
    public async Task Should_Handle_Each_Event_Once_However_Isolated_It_Is(System.Data.IsolationLevel level)
    {
        using var host = Build(services => services.Configure<InboxOptions>(options => options.IsolationLevel = level));

        await Parallel.ForEachAsync(
            Enumerable.Range(0, 100),
            new ParallelOptions { MaxDegreeOfParallelism = 10, CancellationToken = Cancellation },
            async (i, _) => await Receive(host, $"{i / 4}", Launch($"{i / 4}"))
        );

        await ( await Pads(host) ).Order().Should().BeEquivalentTo(Enumerable.Range(0, 25).Select(i => $"{i}").Order());
    }

    // They all wait for the row of the first one, and one of them has to be next.
    [Test]
    [Arguments(System.Data.IsolationLevel.Unspecified)]
    [Arguments(System.Data.IsolationLevel.RepeatableRead)]
    [Arguments(System.Data.IsolationLevel.Serializable)]
    [Arguments(System.Data.IsolationLevel.Snapshot)]
    public async Task Should_Go_On_With_One_Of_Many_Copies_When_The_First_Is_Undone(System.Data.IsolationLevel level)
    {
        if (level == System.Data.IsolationLevel.Snapshot) SkipSqlite("has no transactions with that isolation");
        using var host = Build(services => services.Configure<InboxOptions>(options => options.IsolationLevel = level));
        await host.WithContext(context => context.Database.ExecuteSqlRawAsync(Database.AllowSnapshots, Cancellation));
        for (var round = 0; round < 5; round++)
        {
            var (id, running, finish) = ($"{round}", new TaskCompletionSource(), new TaskCompletionSource());
            var first = Receive(
                host,
                id,
                async (context, token) =>
                {
                    await Launch("undone")(context, token);
                    running.SetResult();
                    await finish.Task;
                    return new Retry();
                }
            );
            await running.Task;
            var others = Enumerable.Range(0, 6).Select(_ => Receive(host, id, Launch(id))).ToArray();
            await HostExtensions.Until(async () => await WaitingForALock() is { }, Cancellation);
            finish.SetResult();
            await first;

            foreach (var other in others) await ( await other ).Value.Should().BeEqualTo(new Done());
        }

        await ( await Pads(host) ).Should().BeEquivalentTo(["0", "1", "2", "3", "4"]);
    }

    // Each has what the other one wants, so the database fails one of them. The broker delivers its event again.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Handle_The_Event_Of_The_Loser_Of_A_Deadlock_Again(bool retries)
    {
        SkipSqlite("has one writer at a time, so no handler runs beside another");
        using var host = Build(services => services.ConfigureDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, retries: retries)));
        await host.WithContext(context => { context.Bookings.AddRange(new Booking { Id = 1 }, new Booking { Id = 2 }); return context.SaveChangesAsync(Cancellation); });
        var both = new[] { new TaskCompletionSource(), new TaskCompletionSource() };
        var attempts = 0;

        Task<Outcome> receive(int first, int then) => Receive(
            host,
            $"{first}",
            async (context, token) =>
            {
                Interlocked.Increment(ref attempts);
                await Book(context, first, token);
                both[first - 1].TrySetResult();
                await both[then - 1].Task;
                await Book(context, then, token);
                return new Done();
            }
        );

        var lost = 0;
        await Task.WhenAll(until(1, 2), until(2, 1));

        await lost.Should().BeEqualTo(1);
        await attempts.Should().BeEqualTo(3);
        await ( await host.WithContext(context => context.Bookings.Select(booking => booking.Seats).ToListAsync(Cancellation)) ).Should().BeEquivalentTo([2, 2]);
        await ( await Handled(host) ).Should().BeEqualTo(2);

        async Task until(int first, int then)
        {
            try
            {
                await receive(first, then);
            }
            catch (Exception)
            {
                Interlocked.Increment(ref lost);
                await receive(first, then);
            }
        }

        static Task Book(LaunchContext context, int id, CancellationToken token) =>
            context.Bookings.Where(booking => booking.Id == id).ExecuteUpdateAsync(set => set.SetProperty(booking => booking.Seats, booking => booking.Seats + 1), token);
    }

    // Each would have read the table the other writes to, and one of them would fail.
    [Test]
    public async Task Should_Not_Make_Serializable_Transactions_Conflict()
    {
        SkipSqlite("has one writer at a time, so no handler runs beside another");
        using var host = Build(services => services.Configure<InboxOptions>(options => options.IsolationLevel = System.Data.IsolationLevel.Serializable));
        using var both = new Barrier(2);

        await Task.WhenAll(Receive(host, "1", Handle("39A")), Receive(host, "2", Handle("40")));

        await ( await Pads(host) ).Should().BeEquivalentTo(["39A", "40"]);

        // Neither commits before both have written.
        Func<LaunchContext, CancellationToken, Task<Outcome>> Handle(string pad) =>
            async (context, token) =>
            {
                var outcome = await Launch(pad)(context, token);
                await Task.Run(() => both.SignalAndWait(TimeSpan.FromSeconds(30), token), token);
                return outcome;
            };
    }

    // PostgreSQL answers the commit with a rollback, and Npgsql says that it is committed. For SQL Server the statement alone failed.
    [Test]
    [Arguments("statement")]
    [Arguments("query")]
    public async Task Should_Not_Count_As_Handled_When_A_Failed_Statement_Was_Caught(string failure)
    {
        using var host = Build();

        Task<Outcome> receive() => Receive(
            host,
            "1",
            async (context, token) =>
            {
                await Launch("39A")(context, token);
                try
                {
                    if (failure == "statement") await context.Database.ExecuteSqlRawAsync(Database.FailingStatement, token);
                    else await context.Database.SqlQueryRaw<int>(Database.FailingQuery).ToListAsync(token);
                }
                catch (DbException) { }

                return new Done();
            }
        );

        if (Database.FailureEndsTransaction) await Assert.That(receive).Throws<InvalidOperationException>().WithMessageContaining(AbortedMessage);
        else await receive();
        await ( await Pads(host) ).Should().BeEquivalentTo(Database.FailureEndsTransaction ? Array.Empty<string>() : ["39A"]);
        await ( await Handled(host) ).Should().BeEqualTo(Database.FailureEndsTransaction ? 0 : 1);
    }

    // As MySQL does for a deadlock, without its driver's noticing. Npgsql doesn't notice this either, and what is committed then is without the
    // event's row and all that was saved before.
    [Test]
    public async Task Should_Not_Count_As_Handled_When_Another_Transaction_Took_The_Place_Of_The_Inboxs()
    {
        using var host = Build();

        await Assert.That(
                         () => Receive(
                             host,
                             "1",
                             async (context, token) =>
                             {
                                 await Launch("39A")(context, token);
                                 try
                                 {
                                     await context.Database.ExecuteSqlRawAsync("ROLLBACK; BEGIN TRANSACTION", token);
                                 }
                                 // The drivers that do notice.
                                 catch (Exception e) when (e is DbException or InvalidOperationException) { }

                                 return new Done();
                             }
                         )
                     )
                    .Throws<InvalidOperationException>()
                    .WithMessageContaining("ended the inbox's transaction");

        await ( await Pads(host) ).Should().BeEmpty();
        await ( await Handled(host) ).Should().BeEqualTo(0);
    }

    // Entity Framework Core makes a savepoint before a save, and the application can make its own.
    [Test]
    [Arguments("save")]
    [Arguments("savepoint")]
    public async Task Should_Handle_An_Event_Whose_Handler_Recovered_From_A_Failure(string how)
    {
        using var host = Build();
        await host.WithContext(context => { context.Bookings.Add(new() { Id = 7 }); return context.SaveChangesAsync(Cancellation); });

        await Receive(
            host,
            "1",
            async (context, token) =>
            {
                await Launch("39A")(context, token);
                if (how == "save")
                {
                    var taken = context.Bookings.Add(new() { Id = 7 });
                    await Assert.That(() => context.SaveChangesAsync(token)).Throws<DbUpdateException>();
                    taken.State = EntityState.Detached;
                }
                else
                {
                    await context.Database.CurrentTransaction!.CreateSavepointAsync("before", token);
                    await Assert.That(() => context.Database.ExecuteSqlRawAsync(Database.FailingStatement, token)).Throws<DbException>();
                    await context.Database.CurrentTransaction.RollbackToSavepointAsync("before", token);
                }

                return await Launch("41")(context, token);
            }
        );

        await ( await Pads(host) ).Should().BeEquivalentTo(["39A", "41"]);
        await ( await Handled(host) ).Should().BeEqualTo(1);
    }

    // It would find its services and the context as the failed attempt left them. The broker's next delivery has its own.
    [Test]
    public async Task Should_Not_Run_The_Handler_Again_With_A_Strategy_That_Retries()
    {
        using var host = Build(services => services.ConfigureDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, retries: true)));
        var runs = 0;

        Task<Outcome> receive() => Receive(
            host,
            "1",
            async (context, token) =>
            {
                await Launch("39A")(context, token);
                return ++runs == 1 ? throw new TimeoutException("Worth another try.") : new Done();
            }
        );

        await Assert.That(receive).Throws<TimeoutException>();
        await runs.Should().BeEqualTo(1);
        await ( await Handled(host) ).Should().BeEqualTo(0);
        await Receive(host, "1", Launch("40"));
        await Receive(host, "1", Launch("41"));
        await ( await Pads(host) ).Should().BeEquivalentTo(["40"]);
    }

    // Until the handler has begun it is safe, and needs no delivery of the broker's.
    [Test]
    public async Task Should_Retry_Until_The_Handler_Begins()
    {
        var begin = new FailingBegin();
        using var host = Build(services => services.ConfigureDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, retries: true).AddInterceptors(begin)));

        await Receive(host, "0", Launch("before"));
        begin.Begun = 0;

        await Receive(host, "1", Launch("39A"));

        await begin.Begun.Should().BeEqualTo(2);
        await ( await Pads(host) ).Should().BeEquivalentTo(["before", "39A"]);
        await ( await Handled(host) ).Should().BeEqualTo(2);
    }

    // Its savepoint is the last thing before the handler.
    [Test]
    public async Task Should_Retry_When_The_Connection_Is_Lost_At_The_Savepoint()
    {
        var savepoint = new FailingSavepoint();
        using var host = Build(services => services.ConfigureDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, retries: true).AddInterceptors(savepoint)));

        await Receive(host, "0", Launch("before"));
        savepoint.Created = 0;

        await Receive(host, "1", Launch("39A"));

        // The inbox's two, and the one Entity Framework Core makes for the handler's save.
        await savepoint.Created.Should().BeEqualTo(3);
        await ( await Pads(host) ).Should().BeEquivalentTo(["before", "39A"]);
        await ( await Handled(host) ).Should().BeEqualTo(2);
    }

    // The commit reached the database, and the connection was lost before anyone heard of it.
    [Test]
    public async Task Should_Know_A_Commit_That_Seemed_To_Fail()
    {
        using var host = Build(services => services.ConfigureDbContext<LaunchContext>(options => options.AddInterceptors(new LostCommit())));

        await Assert.That(() => Receive(host, "1", Launch("39A"))).Throws<TimeoutException>();
        await Receive(host, "1", Launch("40"));

        await ( await Pads(host) ).Should().BeEquivalentTo(["39A"]);
    }

    // The time a handler may take ends while it finishes, or the application stops.
    [Test]
    public async Task Should_Commit_What_Is_Done_When_The_Caller_Is_Gone()
    {
        using var host = Build();
        using var caller = new CancellationTokenSource();
        await using var scope = host.Services.CreateAsyncScope();

        await Inbox<Launched>(scope).HandleAsync(
            "1",
            Source,
            async token =>
            {
                var outcome = await Launch("39A")(scope.ServiceProvider.GetRequiredService<LaunchContext>(), token);
                await caller.CancelAsync();
                return outcome;
            },
            caller.Token
        );

        await ( await Pads(host) ).Should().BeEquivalentTo(["39A"]);
        await ( await Handled(host) ).Should().BeEqualTo(1);
    }

    [Test]
    [Arguments("begin", "already in a transaction")]
    [Arguments("commit", "can't commit the inbox's transaction")]
    [Arguments("rollback", "can't roll back the inbox's transaction")]
    [Arguments("commit elsewhere", "can't commit the inbox's transaction")]
    [Arguments("dispose", "ended the inbox's transaction")]
    public async Task Should_Not_Let_The_Handler_End_The_Transaction(string how, string message)
    {
        using var host = Build();

        Task<Outcome> receive() => Receive(
            host,
            "1",
            async (context, token) =>
            {
                await Launch("39A")(context, token);
                switch (how)
                {
                    case "begin":
                        await context.Database.BeginTransactionAsync(token);
                        break;
                    case "commit":
                        await context.Database.CommitTransactionAsync(token);
                        break;
                    case "rollback":
                        // ReSharper disable once MethodHasAsyncOverloadWithCancellation
                        context.Database.RollbackTransaction();
                        break;
                    case "commit elsewhere":
                        await using (var other = await Share(host, context, token)) await other.Database.CommitTransactionAsync(token);
                        break;
                    default:
                        await context.Database.CurrentTransaction!.DisposeAsync();
                        break;
                }

                return new Done();
            }
        );

        await Assert.That(receive).Throws<InvalidOperationException>().WithMessageContaining(message);
        await ( await Pads(host) ).Should().BeEmpty();
        await ( await Handled(host) ).Should().BeEqualTo(0);
    }

    // Entity Framework Core forgets a transaction whose connection is gone, connects again, and commits the next save by itself. The next
    // delivery would do that work a second time.
    [Test]
    [Arguments("lost, save", "done")]
    [Arguments("lost, save", "retry")]
    [Arguments("lost, query", "done")]
    [Arguments("lost, query", "retry")]
    [Arguments("dispose", "done")]
    [Arguments("dispose, begin", "done")]
    [Arguments("dispose, statement", "done")]
    [Arguments("close", "retry")]
    public async Task Should_Not_Let_The_Handler_Save_Outside_The_Transaction(string how, string answer)
    {
        if (how.StartsWith("lost", StringComparison.Ordinal)) SkipSqlite("is a file, so there is no session to lose");
        var clients = new Clients();
        using var host = Build(
            services =>
            {
                clients.Register(services);
                // Npgsql notices by itself that the connection is gone, and SqlClient when it uses it.
                services.ConfigureDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, Database.NoticesLostConnections(ConnectionString)));
            }
        );
        var refused = 0;

        Task<Outcome> receive() => Receive(
            host,
            "1",
            async (context, token, publisher) =>
            {
                await Launch("39A")(context, token);
                switch (how)
                {
                    case "lost, save":
                        await Disconnect(Database.SessionOf(context.Database.GetDbConnection()));
                        break;
                    case "lost, query":
                        await LoseConnection(context, token);
                        break;
                    case "close":
                        await context.Database.GetDbConnection().CloseAsync();
                        break;
                    case "dispose, statement":
                        // The application's own, which stays open.
                        await context.Database.OpenConnectionAsync(token);
                        goto default;
                    default:
                        await context.Database.CurrentTransaction!.DisposeAsync();
                        break;
                }

                // Whatever a handler goes on with, and however often.
                Func<Task>[] steps =
                [
                    () => context.Launches.CountAsync(token),
                    () => context.Database.ExecuteSqlRawAsync("INSERT INTO \"Launches\" (\"Pad\") VALUES ('statement')", token),
                    () => Launch("40")(context, token),
                    () => context.Launches.Where(launch => launch.Pad == "39A").ExecuteUpdateAsync(set => set.SetProperty(launch => launch.Pad, "updated"), token),
                    () => context.Database.BeginTransactionAsync(token),
                    () => publisher.PublishAsync(new Counted(), cancellationToken: token).AsTask(),
                    () => Launch("41")(context, token),
                ];
                foreach (var step in steps)
                {
                    try
                    {
                        await step();
                    }
                    catch (Exception)
                    {
                        refused++;
                    }
                }

                context.ChangeTracker.Clear();
                return answer == "retry" ? new Retry() : new Done();
            }
        );

        if (answer == "retry") await ( await receive() ).Value.Should().BeEqualTo(new Retry());
        else await Assert.That(receive).ThrowsException();
        await refused.Should().BeGreaterThanOrEqualTo(6);
        await ( await Pads(host) ).Should().BeEmpty();
        await ( await Handled(host) ).Should().BeEqualTo(0);
        await Pushes(host);
        await clients.Pushed.Should().BeEmpty();

        await Receive(host, "1", Launch("again"));
        await ( await Pads(host) ).Should().BeEquivalentTo(["again"]);
    }

    // A behavior around the inbox can write to the same context, whose connection the application can keep open.
    [Test]
    public async Task Should_Let_Go_Of_The_Context_After_An_Event()
    {
        using var host = Build();
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
        await context.Database.OpenConnectionAsync(Cancellation);

        await Inbox<Launched>(scope).HandleAsync("1", Source, token => new(Launch("39A")(context, token)), Cancellation);
        await Launch("40")(context, Cancellation);
        await Inbox<Launched>(scope).HandleAsync("2", Source, token => new(Launch("41")(context, token)), Cancellation);

        await ( await Pads(host) ).Should().BeEquivalentTo(["39A", "40", "41"]);
        await ( await Handled(host) ).Should().BeEqualTo(2);
    }

    // It uses the inbox's connection and transaction, so it loses them too.
    [Test]
    public async Task Should_Not_Let_A_Second_Context_Save_Outside_The_Transaction()
    {
        SkipSqlite("is a file, so there is no session to lose");
        using var host = Build(services => services.ConfigureDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, Database.NoticesLostConnections(ConnectionString))));

        Task<Outcome> receive() => Receive(
            host,
            "1",
            async (context, token) =>
            {
                await using var other = await Share(host, context, token);
                await Launch("39A")(other, token);
                await LoseConnection(context, token);
                foreach (var pad in (string[])["40", "41"])
                {
                    await Assert.That(() => other.Launches.CountAsync(token)).ThrowsException();
                    await Assert.That(() => Launch(pad)(other, token)).ThrowsException();
                }

                return new Done();
            }
        );

        await Assert.That(receive).ThrowsException();
        await ( await Pads(host) ).Should().BeEmpty();
        await ( await Handled(host) ).Should().BeEqualTo(0);
    }

    // It would be recorded as handled, and nothing would ever save them: not a behavior around the inbox either, if its save fails.
    [Test]
    [Arguments("change", true)]
    [Arguments("event", true)]
    [Arguments("cleared", false)]
    public async Task Should_Not_Count_As_Handled_With_Changes_Nobody_Saved(string what, bool refused)
    {
        using var host = Build();

        Task<Outcome> receive() => Receive(
            host,
            "1",
            async (context, token, publisher) =>
            {
                if (what == "event") await publisher.PublishAsync(new Launched("39A"), cancellationToken: token);
                else context.Launches.Add(new() { Pad = "39A" });
                if (what == "cleared") context.ChangeTracker.Clear();
                return new Done();
            }
        );

        if (refused) await Assert.That(receive).Throws<InvalidOperationException>().WithMessageContaining("changes in its DbContext that were not saved");
        else await receive();
        await ( await Handled(host) ).Should().BeEqualTo(refused ? 0 : 1);
    }

    // While the second copy waits for the first one.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Say_That_The_Connection_Was_Lost_Before_The_Handler_Began(bool retries)
    {
        SkipSqlite("is a file, so there is no session to lose");
        using var host = Build(services => services.ConfigureDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, retries: retries)));
        var (running, finish) = (new TaskCompletionSource(), new TaskCompletionSource());

        var one = Receive(
            host,
            "1",
            async (context, token) =>
            {
                running.SetResult();
                await finish.Task;
                return new Retry();
            }
        );
        await running.Task;
        var two = Receive(host, "1", Launch("39A"));
        int? waiting = null;
        await HostExtensions.Until(async () => ( waiting = await WaitingForALock() ) is { }, Cancellation);
        await Disconnect(waiting!.Value);
        finish.SetResult();
        await one;

        if (retries) await ( await two ).Value.Should().BeEqualTo(new Done());
        else await Assert.That(() => two).Throws<DbUpdateException>();
        await ( await Pads(host) ).Should().BeEquivalentTo(retries ? ["39A"] : Array.Empty<string>());
    }

    // The handler would save its changes with another one, outside of the transaction.
    [Test]
    public async Task Should_Refuse_A_Context_That_Is_Not_The_Handlers()
    {
        using var host = Build(services => services.AddTransient(provider => ActivatorUtilities.CreateInstance<LaunchContext>(provider)));

        await Assert.That(() => host.StartAsync(Cancellation)).Throws<InvalidOperationException>().WithMessageContaining("registered as transient");
        await Assert.That(() => Receive(host, "1", Launch("39A"))).Throws<InvalidOperationException>().WithMessageContaining("registered as transient");
    }

    // Something around the inbox tries again: the context still tracks what was rolled back, so a handler can take it for saved.
    [Test]
    [Arguments("throw")]
    [Arguments("retry")]
    public async Task Should_Not_Run_Again_In_The_Scope_Of_A_Failure(string how)
    {
        using var host = Build();
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
        var runs = 0;
        async Task<Outcome> receive() => await Inbox<Launched>(scope).HandleAsync(
            "1",
            Source,
            async token =>
            {
                if (await context.Bookings.FindAsync([5], token) is null)
                {
                    context.Bookings.Add(new() { Id = 5 });
                    await context.SaveChangesAsync(token);
                }

                return ++runs > 1 ? new Done() : how == "retry" ? new Retry() : throw new TimeoutException();
            },
            Cancellation
        );

        if (how == "retry") await receive();
        else await Assert.That(receive).Throws<TimeoutException>();
        await Assert.That(receive).Throws<InvalidOperationException>().WithMessageContaining("in a scope of its own");

        await runs.Should().BeEqualTo(1);
        await ( await Handled(host) ).Should().BeEqualTo(0);
    }

    // Text has a length, though the columns are only there to be read and the key tells events apart, and a time is a number.
    [Test]
    public async Task Should_Follow_The_Conventions_Of_The_Applications_Model()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Services.AddDbContext<ShortContext>(options => options.UseDatabase(Database.Kind, ConnectionString));
        builder.Services.AddInboxEvent<ShortContext, Launched>(Control, nameof(Launched));
        using var host = builder.Build();
        await using (var scope = host.Services.CreateAsyncScope()) await scope.ServiceProvider.GetRequiredService<ShortContext>().GetService<IRelationalDatabaseCreator>().CreateTablesAsync(Cancellation);
        // The pair of the emoji is where the text is cut.
        var source = "/234567\U0001F680-one";
        var runs = 0;

        foreach (var from in (string[])[source, source, "/234567\U0001F680-two"])
        {
            await using var scope = host.Services.CreateAsyncScope();
            await Inbox<Launched>(scope).HandleAsync("1", from, _ => { runs++; return new(new Done()); }, Cancellation);
        }

        await runs.Should().BeEqualTo(2);
        var cleaner = host.Services.GetServices<IInboxCleaner>().Single();
        await cleaner.CleanAsync(Cancellation);
        await using var read = host.Services.CreateAsyncScope();
        await ( await read.ServiceProvider.GetRequiredService<ShortContext>().Set<InboxMessage>().Select(row => $"{row.Subscription} {row.Source}").Distinct().ToListAsync(Cancellation) )
             .Should().BeEquivalentTo(["launch-c /234567"]);

        var old = DateTime.UtcNow - TimeSpan.FromDays(8);
        await read.ServiceProvider.GetRequiredService<ShortContext>().Set<InboxMessage>().ExecuteUpdateAsync(set => set.SetProperty(row => row.HandledAt, old), Cancellation);
        await cleaner.CleanAsync(Cancellation);
        await ( await read.ServiceProvider.GetRequiredService<ShortContext>().Set<InboxMessage>().CountAsync(Cancellation) ).Should().BeEqualTo(0);
    }

    // The way for a handler that something else calls too.
    [Test]
    public async Task Should_Let_The_Handler_Use_The_Transaction_There_Is()
    {
        using var host = Build();

        await Receive(
            host,
            "1",
            async (context, token) =>
            {
                await using var own = context.Database.CurrentTransaction is null ? await context.Database.BeginTransactionAsync(token) : null;
                await Launch("39A")(context, token);
                if (own is { }) await own.CommitAsync(token);
                return new Done();
            }
        );

        await ( await Pads(host) ).Should().BeEquivalentTo(["39A"]);
        await ( await Handled(host) ).Should().BeEqualTo(1);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Refuse_A_Transaction_It_Did_Not_Begin(bool ambient)
    {
        if (ambient) SkipSqlite("has no support for System.Transactions");
        using var host = Build();
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
        using var around = ambient ? new TransactionScope(TransactionScopeAsyncFlowOption.Enabled) : null;
        await using var transaction = ambient ? null : await context.Database.BeginTransactionAsync(Cancellation);

        await Assert.That(async () => await Inbox<Launched>(scope).HandleAsync("1", Source, token => new(Launch("39A")(context, token)), Cancellation))
                    .Throws<InvalidOperationException>()
                    .WithMessageContaining("a transaction was begun before the inbox ran");
    }

    // The two ways a handler can have a second DbContext.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Cover_A_Second_Context_Only_On_The_Same_Connection(bool shares)
    {
        if (!shares) SkipSqlite("has one writer at a time, so a second connection fails in a handler, as SqliteTests has it");
        using var host = Build();

        await Receive(
            host,
            "1",
            async (context, token) =>
            {
                await using var other = shares ? await Share(host, context, token) : new LaunchContext(new DbContextOptionsBuilder<LaunchContext>().UseDatabase(Database.Kind, ConnectionString).Options);
                other.Launches.Add(new() { Pad = "39A" });
                await other.SaveChangesAsync(token);
                return new Retry();
            }
        );

        await ( await Pads(host) ).Should().BeEquivalentTo(shares ? [] : (string[])["39A"]);
    }

    // To the broker through the outbox, and to clients both of an event it keeps and of one only they get.
    [Test]
    public async Task Should_Publish_Once_And_After_The_Commit()
    {
        var clients = new Clients();
        using var host = Build(clients.Register);

        await Assert.That(() => Receive(host, "1", Publishing(host, new TimeoutException()))).Throws<TimeoutException>();
        await Pushes(host);
        await clients.Pushed.Should().BeEmpty();
        await ( await Waiting(host) ).Should().BeEqualTo(0);

        await Receive(host, "1", Publishing(host, null));
        await Receive(host, "1", Publishing(host, null));

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["launched, 1 handled", "counted, 1 handled"]);
        await ( await Waiting(host) ).Should().BeEqualTo(1);
        await Logs.Of(LogLevel.Warning).Should().BeEmpty();

        Func<LaunchContext, CancellationToken, IEventPublisher, Task<Outcome>> Publishing(IHost application, Exception? failure) =>
            async (context, token, publisher) =>
            {
                clients.State = async () => $"{await Handled(application)} handled";
                await publisher.PublishAsync(new Launched("39A"), cancellationToken: token);
                await publisher.PublishAsync(new Counted(), cancellationToken: token);
                await context.SaveChangesAsync(token);
                await Pushes(host);
                await clients.Pushed.Should().BeEmpty();
                return failure is { } ? throw failure : new Done();
            };
    }

    // An application that only receives has no outbox, and what it tells its own clients still waits.
    [Test]
    public async Task Should_Push_After_The_Commit_Without_An_Outbox()
    {
        var clients = new Clients();
        var builder = Host.CreateEmptyApplicationBuilder(new());
        // As EventsJoint does. The inbox needs no publisher of its own.
        builder.Services.AddLaunchPadEvents();
        builder.Services.AddDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, ConnectionString));
        builder.Services.AddInboxEvent<LaunchContext, Launched>(Control, nameof(Launched));
        clients.Register(builder.Services);
        using var host = builder.Build();
        clients.State = async () => $"{await Handled(host)} handled";

        await Receive(
            host,
            "1",
            async (_, token, publisher) =>
            {
                await publisher.PublishAsync(new Counted(), cancellationToken: token);
                await Pushes(host);
                await clients.Pushed.Should().BeEmpty();
                return new Done();
            }
        );

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["counted, 1 handled"]);
    }

    // The row is not one of the handler's entities.
    [Test]
    public async Task Should_Leave_Nothing_In_The_Context_Of_The_Handler()
    {
        using var host = Build();

        await Receive(
            host,
            "1",
            async (context, token) =>
            {
                await context.ChangeTracker.Entries().Should().BeEmpty();
                await context.Database.AutoSavepointsEnabled.Should().BeTrue();
                context.ChangeTracker.Clear();
                return await Launch("39A")(context, token);
            }
        );

        await ( await Handled(host) ).Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Say_On_The_Span_Of_The_Delivery_That_It_Is_A_Repeat()
    {
        using var host = Build();
        using var listener = new ActivityListener { ShouldListenTo = source => source.Name == EventsInstrumentation.Name, Sample = (ref _) => ActivitySamplingResult.AllData };
        ActivitySource.AddActivityListener(listener);

        var first = await Deliver();
        var second = await Deliver();

        await first.GetTagItem("launchpad.event.repeated").Should().BeNull();
        await second.GetTagItem("launchpad.event.repeated").Should().BeEqualTo(true);

        async Task<Activity> Deliver()
        {
            using var span = ReceivingInstrumentation.StartProcess("test", "launched", Control, nameof(Launched), new() { Id = "1", Content = default });
            // The mediator can have a span of its own.
            using var inner = new Activity("inner").Start();
            await Receive(host, "1", Launch("39A"));
            return span;
        }
    }

    [Test]
    public async Task Should_Delete_Old_Events_In_The_Background()
    {
        using var host = Build(services => services.Configure<InboxOptions>(options => options.CleaningInterval = TimeSpan.FromMilliseconds(50)));
        // More than it deletes at once.
        await Insert(host, 250, TimeSpan.FromDays(7) + TimeSpan.FromMinutes(5), "old");
        await Insert(host, 10, TimeSpan.FromDays(7) - TimeSpan.FromMinutes(5), "new");

        await host.StartAsync(Cancellation);
        await HostExtensions.Until(async () => await Handled(host) == 10, Cancellation);
        await Task.Delay(200, Cancellation);
        await host.StopAsync(Cancellation);

        await ( await Handled(host) ).Should().BeEqualTo(10);
    }

    // A handler can run for as long as it likes, and its event's row is not committed until then.
    [Test]
    [Arguments(1)]
    [Arguments(300)]
    public async Task Should_Delete_Old_Events_While_Others_Are_Handled(int count)
    {
        SkipSqlite("has one writer at a time, so nothing is deleted while a handler runs, as SqliteTests has it");
        using var host = Build();
        await Insert(host, count, TimeSpan.FromDays(8), "old");
        await Insert(host, 50, TimeSpan.FromDays(1), "new");
        var (running, finish) = (new TaskCompletionSource(), new TaskCompletionSource());
        var receive = Receive(
            host,
            "1",
            async (_, _) =>
            {
                running.SetResult();
                await finish.Task;
                return new Done();
            }
        );
        await running.Task;

        // Two instances of the application do it at the same time.
        using var other = Build();
        await Task.WhenAll(new[] { host, other }.Select(each => each.Services.GetServices<IInboxCleaner>().Single().CleanAsync(Cancellation))).WaitAsync(TimeSpan.FromMinutes(1), Cancellation);

        finish.SetResult();
        await receive;
        await ( await Handled(host) ).Should().BeEqualTo(51);
    }

    // An application that stops is no error, and a commit that is cancelled can have happened or not.
    [Test]
    public async Task Should_Commit_What_It_Deleted_When_It_Is_Stopped()
    {
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);
        using var host = Build(services => services.ConfigureDbContext<LaunchContext>(options => options.AddInterceptors(new StopsAtTheCommit(stopping))));
        await Insert(host, 5, TimeSpan.FromDays(8), "old");

        await host.Services.GetServices<IInboxCleaner>().Single().CleanAsync(stopping.Token);

        await stopping.IsCancellationRequested.Should().BeTrue();
        await ( await Handled(host) ).Should().BeEqualTo(0);
        await Logs.Of(LogLevel.Error).Should().BeEmpty();
    }

    // It would wait for each of the other's transactions in turn, only to find that there is nothing left to delete.
    [Test]
    public async Task Should_Leave_The_Rest_To_An_Instance_That_Is_Ahead()
    {
        SkipSqlite("has one writer at a time, so nobody is ahead");
        using var host = Build();
        await Insert(host, 300, TimeSpan.FromDays(8), "old");
        var cleaner = host.Services.GetServices<IInboxCleaner>().Single();
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
        var messages = context.Set<InboxMessage>();
        var key = await messages.OrderBy(message => message.HandledAt).ThenBy(message => message.Key).Skip(149).Select(message => message.Key).FirstAsync(Cancellation);
        await using var ahead = await context.Database.BeginTransactionAsync(Cancellation);
        await messages.Where(message => message.Key == key).ExecuteDeleteAsync(Cancellation);

        var clean = cleaner.CleanAsync(Cancellation);
        await HostExtensions.Until(async () => await WaitingForALock() is { }, Cancellation);
        // What it deleted before is committed, and holds up nobody.
        await ( await Handled(host) ).Should().BeEqualTo(200);
        await ahead.CommitAsync(Cancellation);
        await clean;
        await ( await Handled(host) ).Should().BeEqualTo(150);

        // The next time it does all of it, if the other one didn't.
        await cleaner.CleanAsync(Cancellation);
        await ( await Handled(host) ).Should().BeEqualTo(0);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Leave_Cleaning_To_The_Application(bool sends)
    {
        using var host = Build(
            services =>
            {
                services.Configure<OutboxOptions>(options => options.SendInBackground = sends);
                services.Configure<InboxOptions>(options => (options.CleanInBackground, options.CleaningInterval, options.Retention) = (!sends, TimeSpan.FromMilliseconds(20), TimeSpan.FromMinutes(1)));
            }
        );
        await Insert(host, 5, TimeSpan.FromMinutes(2), "old");
        await host.Launch("39A", Cancellation);

        await host.StartAsync(Cancellation);
        await HostExtensions.Until(async () => sends ? await Waiting(host) == 0 : await Handled(host) == 0, Cancellation);
        await Task.Delay(200, Cancellation);
        await host.StopAsync(Cancellation);

        await ( await Handled(host) ).Should().BeEqualTo(sends ? 5 : 0);
        await ( await Waiting(host) ).Should().BeEqualTo(sends ? 0 : 1);
        // What a timer does.
        foreach (var cleaner in host.Services.GetServices<IInboxCleaner>()) await cleaner.CleanAsync(Cancellation);
        await ( await Handled(host) ).Should().BeEqualTo(0);
    }

    [Test]
    public async Task Should_Say_What_To_Do_With_A_Context_The_Application_Did_Not_Register()
    {
        using var host = Build(services => services.AddScoped(_ => new LaunchContext(new DbContextOptionsBuilder<LaunchContext>().UseDatabase(Database.Kind, ConnectionString).Options)));

        await Assert.That(() => Receive(host, "1", Launch("39A"))).Throws<InvalidOperationException>().WithMessageContaining("register it with AddDbContext, under its own type");
    }

    [Test]
    public async Task Should_Register_An_Event_Of_A_Subscription_Once()
    {
        using var host = Build(services => services.AddInboxEvent<LaunchContext, Launched>(Control, nameof(Launched)));
        await using var scope = host.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetServices<IEventInbox<Launched, Outcome>>().Should().HaveSingleItem();
        await scope.ServiceProvider.GetServices<IEventTransaction>().Should().HaveSingleItem();
        await host.Services.GetServices<IInboxCleaner>().Should().HaveSingleItem();
    }

    private IHost Build(Action<IServiceCollection>? services = null) =>
        Build(
            new FakeSender(),
            services: collection =>
            {
                collection.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Information));
                collection.AddInboxEvent<LaunchContext, Launched>(Control, nameof(Launched));
                collection.AddInboxEvent<LaunchContext, Held>(Control, nameof(Held));
                services?.Invoke(collection);
            }
        );

    private static Task<Outcome> Receive(IHost host, string id, Func<LaunchContext, CancellationToken, Task<Outcome>> handler, string? source = Source, string subscription = Control) =>
        Receive<Launched>(host, id, (context, token, _) => handler(context, token), source, subscription);

    private static Task<Outcome> Receive<TEvent>(IHost host, string id, Func<LaunchContext, CancellationToken, Task<Outcome>> handler) =>
        Receive<TEvent>(host, id, (context, token, _) => handler(context, token));

    private static Task<Outcome> Receive(IHost host, string id, Func<LaunchContext, CancellationToken, IEventPublisher, Task<Outcome>> handler) => Receive<Launched>(host, id, handler);

    /// <summary>What a delivery does: it has a scope of its own, which the inbox shares with the handler.</summary>
    private static async Task<Outcome> Receive<TEvent>(IHost host, string id, Func<LaunchContext, CancellationToken, IEventPublisher, Task<Outcome>> handler, string? source = Source, string subscription = Control)
    {
        // On a thread of its own, as a broker's client does it: SQLite's client waits for the other writer on the thread that asks.
        await Task.Yield();
        await using var scope = host.Services.CreateAsyncScope();
        return await Inbox<TEvent>(scope, subscription)
           .HandleAsync(id, source, token => new(handler(scope.ServiceProvider.GetRequiredService<LaunchContext>(), token, scope.ServiceProvider.GetRequiredService<IEventPublisher>())), Cancellation);
    }

    private static IEventInbox<TEvent, Outcome> Inbox<TEvent>(AsyncServiceScope scope, string subscription = Control) =>
        scope.ServiceProvider.GetServices<IEventInbox<TEvent, Outcome>>().Single(inbox => inbox.Subscription == subscription);

    private static Func<LaunchContext, CancellationToken, Task<Outcome>> Launch(string pad) =>
        async (context, token) =>
        {
            context.Launches.Add(new() { Pad = pad });
            await context.SaveChangesAsync(token);
            return new Done();
        };

    private static async Task<LaunchContext> Share(IHost host, LaunchContext context, CancellationToken cancellationToken)
    {
        var other = ActivatorUtilities.CreateInstance<LaunchContext>(host.Services.CreateScope().ServiceProvider);
        other.Database.SetDbConnection(context.Database.GetDbConnection());
        await other.Database.UseTransactionAsync(context.Database.CurrentTransaction!.GetDbTransaction(), cancellationToken);
        return other;
    }

    private Task Disconnect(int session) => Database.Disconnect(ConnectionString, session, Cancellation);

    /// <summary>Ends the session of a context in a transaction, and waits until its client knows.</summary>
    private async Task LoseConnection(LaunchContext context, CancellationToken cancellationToken)
    {
        var (connection, transaction) = (context.Database.GetDbConnection(), context.Database.CurrentTransaction!.GetDbTransaction());
        await Disconnect(Database.SessionOf(connection));
        await HostExtensions.Until(() => Database.HasNoticed(connection, transaction, cancellationToken), cancellationToken);
    }

    private Task<int?> WaitingForALock() => Database.WaitingForALock(ConnectionString, Cancellation);

    private static Task<List<string>> Pads(IHost host) => host.WithContext(context => context.Launches.Select(launch => launch.Pad).ToListAsync(Cancellation));

    private static Task<int> Handled(IHost host) => host.WithContext(context => context.Set<InboxMessage>().CountAsync(Cancellation));

    private Task<int> Insert(IHost host, int count, TimeSpan age, string prefix) =>
        host.WithContext(context => context.Database.ExecuteSqlAsync(Database.HandledBefore(count, age, prefix), Cancellation));

    /// <summary>Stops the application at the moment a transaction is to be committed.</summary>
    private sealed class StopsAtTheCommit(CancellationTokenSource stopping) : DbTransactionInterceptor
    {
        public override async ValueTask<InterceptionResult> TransactionCommittingAsync(
            DbTransaction transaction,
            TransactionEventData eventData,
            InterceptionResult result,
            CancellationToken cancellationToken = default
        )
        {
            await stopping.CancelAsync();
            return result;
        }
    }

    private sealed class ShortContext(DbContextOptions<ShortContext> options) : DbContext(options)
    {
        // Beside the tables of the test's other application.
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            foreach (var entity in modelBuilder.Model.GetEntityTypes()) entity.SetTableName($"Short{entity.GetTableName()}");
        }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.Properties<string>().HaveMaxLength(8);
            configurationBuilder.Properties<DateTime>().HaveConversion<DateTimeToBinaryConverter>();
        }
    }

    /// <summary>No broker's host lists it.</summary>
    private sealed record Counted;

    private sealed class Clients : IEventPusher<Launched>, IEventPusher<Counted>
    {
        public ConcurrentQueue<string> Pushed { get; } = [];

        /// <summary>What another connection sees when an event is pushed.</summary>
        public Func<Task<string>> State { get; set; } = () => Task.FromResult("");

        public void Register(IServiceCollection services) => services.AddSingleton<IEventPusher<Launched>>(this).AddSingleton<IEventPusher<Counted>>(this);

        public async ValueTask PushAsync(PublishedEvent<Launched> published, CancellationToken cancellationToken) => Pushed.Enqueue($"launched, {await State()}");

        public async ValueTask PushAsync(PublishedEvent<Counted> published, CancellationToken cancellationToken) => Pushed.Enqueue($"counted, {await State()}");
    }

    /// <summary>The first transaction can't begin, in a way that is worth another try.</summary>
    private sealed class FailingBegin : DbTransactionInterceptor
    {
        // The database is checked in a transaction too, before the first event.
        public int Begun { get; set; } = 1;

        public override ValueTask<InterceptionResult<DbTransaction>> TransactionStartingAsync(
            DbConnection connection,
            TransactionStartingEventData eventData,
            InterceptionResult<DbTransaction> result,
            CancellationToken cancellationToken = default
        ) => ++Begun == 1 ? throw new TimeoutException("The connection is gone.") : new(result);
    }

    private sealed class FailingSavepoint : DbTransactionInterceptor
    {
        // The check of the database makes some too, before the first event.
        public int Created { get; set; } = 1;

        public override ValueTask<InterceptionResult> CreatingSavepointAsync(
            DbTransaction transaction,
            TransactionEventData eventData,
            InterceptionResult result,
            CancellationToken cancellationToken = default
        ) => ++Created == 1 ? throw new TimeoutException("The connection is gone.") : new(result);
    }

    /// <summary>Commits the first transaction, and then the connection is lost.</summary>
    private sealed class LostCommit : DbTransactionInterceptor
    {
        private int _commits;

        public override async ValueTask<InterceptionResult> TransactionCommittingAsync(
            DbTransaction transaction,
            TransactionEventData eventData,
            InterceptionResult result,
            CancellationToken cancellationToken = default
        )
        {
            if (++_commits > 1) return result;
            await transaction.CommitAsync(cancellationToken);
            throw new TimeoutException("The connection is gone.");
        }
    }
}
