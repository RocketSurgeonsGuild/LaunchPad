using System.Data.Common;

using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Tests;

#pragma warning disable CA2025 // Every task that uses a host is awaited before the host is disposed

namespace Events.EntityFramework.Tests;

/// <summary>Several deliveries at once, of one event and of several: each event is handled once, whichever transaction the database lets go first.</summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class InboxConcurrencyTests(TestDatabase database) : InboxTest(database)
{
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
        await Wait.Until(async () => await Database.WaitingForALock(ConnectionString, Cancellation) is { }, Cancellation);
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
            await Wait.Until(async () => await Database.CountWaitingForALock(ConnectionString, Cancellation) == others.Length, Cancellation);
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
        var done = new[] { new TaskCompletionSource(), new TaskCompletionSource() };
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
                done[first - 1].SetResult();
            }
            // Entity Framework Core wraps what may be tried again.
            catch (Exception e) when (e.GetBaseException() is DbException)
            {
                Interlocked.Increment(ref lost);
                // Until the winner has woken up and taken it, the row it waits for is free, and this one could take it again first.
                await done[then - 1].Task.WaitAsync(Wait.Limit, Cancellation);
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
                await ( await Task.Run(() => both.SignalAndWait(Wait.Limit, token), token) ).Should().BeTrue();
                return outcome;
            };
    }
}
