using System.Collections.Concurrent;

using EntityFramework.Events.Tests.Sender;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Rocket.Surgery.LaunchPad.EntityFramework.Events;
using Rocket.Surgery.LaunchPad.Events;

namespace EntityFramework.Events.Tests;

/// <summary>
///     One instance holds the outbox's lease at a time, by the database's clock, and another takes over when it ends.
/// </summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class OutboxLeaseTests(TestDatabase database) : OutboxTest(database)
{
    // The first round starts without the lease's row, which one of them inserts.
    [Test]
    public async Task Should_Give_A_Free_Lease_To_One_Of_Many()
    {
        using var host = Build(new FakeSender());
        for (var round = 0; round < 100; round++)
        {
            var leases = Enumerable.Range(0, 16).Select(_ => Lease(host, TimeSpan.FromMinutes(1))).ToArray();

            var held = await Task.WhenAll(leases.Select(lease => lease.HoldAsync(TimeSpan.FromSeconds(30), Cancellation)));

            await held.Count(answer => answer == LeaseAnswer.Held).Should().BeEqualTo(1);
            await held.Count(answer => answer == LeaseAnswer.Elsewhere).Should().BeEqualTo(15);
            await leases[Array.IndexOf(held, LeaseAnswer.Held)].ReleaseAsync(Cancellation);
        }

        await ( await host.WithContext(context => context.Set<OutboxLease>().CountAsync(Cancellation)) ).Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Take_Over_A_Lease_That_Ended()
    {
        using var host = Build(new FakeSender());
        var (first, second) = (Lease(host, TimeSpan.FromSeconds(5)), Lease(host, TimeSpan.FromSeconds(5)));
        // The first lease connects, inserts the row and compiles the queries, which would take its time out of the lease.
        var warmUp = Lease(host, TimeSpan.FromMinutes(1));
        await warmUp.HoldAsync(TimeSpan.FromSeconds(1), Cancellation);
        await warmUp.ReleaseAsync(Cancellation);

        await ( await first.HoldAsync(TimeSpan.FromSeconds(1), Cancellation) ).Should().BeEqualTo(LeaseAnswer.Held);
        await ( await second.HoldAsync(TimeSpan.FromSeconds(1), Cancellation) ).Should().BeEqualTo(LeaseAnswer.Elsewhere);
        await Task.Delay(TimeSpan.FromSeconds(5.2), Cancellation);
        await ( await second.HoldAsync(TimeSpan.FromSeconds(1), Cancellation) ).Should().BeEqualTo(LeaseAnswer.Held);

        // The first knows it by itself, and doesn't end a lease that is no longer its own.
        await ( await first.RenewAsync(TimeSpan.Zero, Cancellation) ).Should().BeEqualTo(LeaseAnswer.TooLate);
        await first.ReleaseAsync(Cancellation);
        await ( await first.HoldAsync(TimeSpan.FromSeconds(1), Cancellation) ).Should().BeEqualTo(LeaseAnswer.Elsewhere);
    }

    [Test]
    public async Task Should_Take_Over_At_Once_From_An_Instance_That_Stopped()
    {
        var (first, second) = (new FakeSender(), new FakeSender());
        using var stopping = Build(first, options => options.LeaseDuration = TimeSpan.FromHours(1));
        using var staying = Build(second, options => options.LeaseDuration = TimeSpan.FromHours(1));
        await stopping.StartAsync(Cancellation);
        await stopping.Launch("39A", Cancellation);
        await HostExtensions.Until(() => !first.Sent.IsEmpty, Cancellation);
        await staying.StartAsync(Cancellation);

        await stopping.StopAsync(Cancellation);
        await staying.Launch("40", Cancellation);

        await HostExtensions.Until(() => !second.Sent.IsEmpty, Cancellation);
        await staying.StopAsync(Cancellation);
        await first.SentJson.Should().BeEquivalentTo(["""{"pad":"39A"}"""]);
        await second.SentJson.Should().BeEquivalentTo(["""{"pad":"40"}"""]);
    }

    [Test]
    public async Task Should_Send_Each_Event_From_One_Instance_Only()
    {
        var senders = Enumerable.Range(0, 4).Select(_ => new FakeSender()).ToArray();
        // The lease is longer than the test: one that lost it before it deleted what it sent would rightly leave those events to the next.
        var hosts = senders.Select(sender => Build(sender)).ToArray();
        foreach (var host in hosts) await host.StartAsync(Cancellation);

        await Parallel.ForAsync(0, 200, Cancellation, async (i, token) => await hosts[i % 4].Launch($"{i}", token));
        await HostExtensions.Until(async () => await Waiting(hosts[0]) == 0, Cancellation);
        foreach (var host in hosts)
        {
            await host.StopAsync(Cancellation);
            host.Dispose();
        }

        await senders.Sum(sender => sender.Sent.Count).Should().BeEqualTo(200);
        await senders.SelectMany(sender => sender.Sent).Select(e => e.Id).Distinct().Count().Should().BeEqualTo(200);
    }

    // Two instances' clocks can disagree by more than the lease, so no time of the application's may reach the lease.
    [Test]
    public async Task Should_Take_Every_Time_From_The_Database()
    {
        var commands = new ConcurrentQueue<string>();
        using var host = Build(
            new FakeSender(),
            services: services => services.ConfigureDbContext<LaunchContext>(
                options => options.LogTo(commands.Enqueue, [Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.CommandExecuted]).EnableSensitiveDataLogging()
            )
        );
        var (store, holder) = (Store(host), Guid.NewGuid());

        await store.TakeLeaseAsync(holder, TimeSpan.FromMinutes(1), Cancellation);
        await store.RefuseAsync(new() { Sequence = 1, EventId = "1", EventHost = "", EventName = "", Time = default, Content = [] }, "too large", Cancellation);
        await store.ReleaseLeaseAsync(holder, Cancellation);

        var updates = commands.Where(command => command.Contains("UPDATE", StringComparison.Ordinal)).ToArray();
        await updates.Length.Should().BeGreaterThanOrEqualTo(3);
        await updates.Should().All(update => update.Contains(Database.Clock, StringComparison.Ordinal) && !update.Contains("DbType = DateTime", StringComparison.Ordinal));
    }

    // The database gives it the lease, and the answer comes when nobody waits for it any more. Without a word the others would wait an hour.
    [Test]
    public async Task Should_Give_Up_A_Lease_It_Got_While_It_Was_Stopped()
    {
        var (taking, second) = (new Taking(), new FakeSender());
        using var stopping = Build(new FakeSender(), options => options.LeaseDuration = TimeSpan.FromHours(1), services => services.ConfigureDbContext<LaunchContext>(options => options.AddInterceptors(taking)));
        using var other = Build(second);
        await stopping.StartAsync(Cancellation);
        await taking.Taken.WaitAsync(Cancellation);

        await stopping.StopAsync(Cancellation);
        await other.Launch("39A", Cancellation);
        await other.StartAsync(Cancellation);

        await HostExtensions.Until(() => !second.Sent.IsEmpty, Cancellation);
        await other.StopAsync(Cancellation);
    }

    private static OutboxStore<LaunchContext> Store(IHost host) =>
        new(host.Services.GetRequiredService<IServiceScopeFactory>(), host.Services.GetRequiredService<EventsDatabase<LaunchContext>>(), host.Services.GetRequiredService<OutboxTables>());

    private static HeldLease Lease(IHost host, TimeSpan duration) => new(Store(host), duration);

    /// <summary>The first lease is taken in the database, and its answer is held back until the question is cancelled.</summary>
    private sealed class Taking : Microsoft.EntityFrameworkCore.Diagnostics.DbCommandInterceptor
    {
        private readonly TaskCompletionSource _taken = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Taken => _taken.Task;

        public override async ValueTask<int> NonQueryExecutedAsync(
            System.Data.Common.DbCommand command,
            Microsoft.EntityFrameworkCore.Diagnostics.CommandExecutedEventData eventData,
            int result,
            CancellationToken cancellationToken = default
        )
        {
            if (result == 0 || !command.CommandText.Contains("UPDATE", StringComparison.Ordinal) || !_taken.TrySetResult()) return result;
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return result;
        }
    }
}
