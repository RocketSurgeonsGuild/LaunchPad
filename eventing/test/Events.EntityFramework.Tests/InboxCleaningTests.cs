using System.Data.Common;
using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Tests;

#pragma warning disable CA2025 // Every task that uses a host is awaited before the host is disposed

namespace Events.EntityFramework.Tests;

/// <summary>The rows of events that were handled long ago are deleted, without holding up the events that are handled now.</summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class InboxCleaningTests(TestDatabase database) : InboxTest(database)
{
    [Test]
    public async Task Should_Delete_Old_Events_In_The_Background()
    {
        using var host = Build(services => services.Configure<InboxOptions>(options => options.CleaningInterval = TimeSpan.FromMilliseconds(50)));
        // More than it deletes at once.
        await Insert(host, 250, TimeSpan.FromDays(7) + TimeSpan.FromMinutes(5), "old");
        await Insert(host, 10, TimeSpan.FromDays(7) - TimeSpan.FromMinutes(5), "new");

        await host.StartAsync(Cancellation);
        await Wait.Until(async () => await Handled(host) == 10, Cancellation);
        // It deletes this one the next time, and has looked at the new ones once more by then.
        await Insert(host, 1, TimeSpan.FromDays(8), "next");
        await Wait.Until(async () => await Handled(host) <= 10, Cancellation);
        await host.StopAsync(Cancellation);

        await ( await Handled(host) ).Should().BeEqualTo(10);
    }

    [Test]
    public async Task Should_Count_What_Is_Remembered()
    {
        using var host = Build();
        var store = host.Services.GetRequiredKeyedService<IInboxStore>(typeof(LaunchContext).ToString());
        await ( await store.MeasureAsync(100, Cancellation) ).Should().BeEqualTo(new InboxContents(0, null));
        await Insert(host, 4, TimeSpan.FromDays(1), "new");
        await Insert(host, 1, TimeSpan.FromDays(3), "old");
        var oldest = await host.WithContext(context => context.Set<InboxMessage>().MinAsync(message => message.HandledAt, Cancellation));

        await ( await store.MeasureAsync(100, Cancellation) ).Should().BeEqualTo(new InboxContents(5, oldest));
        // No further than it may.
        await ( await store.MeasureAsync(2, Cancellation) ).Should().BeEqualTo(new InboxContents(2, oldest));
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
        await Wait.Until(async () => await WaitingForALock() is { }, Cancellation);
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
        await Wait.Until(async () => sends ? await Waiting(host) == 0 : await Handled(host) == 0, Cancellation);
        // The service of the other never began.
        var began = host.Services.GetServices<IHostedService>().OfType<BackgroundService>().Where(service => service.ExecuteTask is { }).Select(service => service.GetType().Name);
        await began.Where(name => name is "InboxBackgroundService" or "OutboxBackgroundService").Should().BeEquivalentTo([sends ? "OutboxBackgroundService" : "InboxBackgroundService"]);
        await host.StopAsync(Cancellation);

        await ( await Handled(host) ).Should().BeEqualTo(sends ? 5 : 0);
        await ( await Waiting(host) ).Should().BeEqualTo(sends ? 0 : 1);
        // What a timer does.
        foreach (var cleaner in host.Services.GetServices<IInboxCleaner>()) await cleaner.CleanAsync(Cancellation);
        await ( await Handled(host) ).Should().BeEqualTo(0);
    }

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
}
