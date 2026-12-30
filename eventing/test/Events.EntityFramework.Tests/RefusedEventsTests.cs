using System.Data.Common;

using Events.EntityFramework.Tests.Sender;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Events;

namespace Events.EntityFramework.Tests;

/// <summary>What the outbox's table keeps of an event that can't be sent and of one the broker refused, whatever the database.</summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class RefusedEventsTests(TestDatabase database) : OutboxTest(database)
{
    [Test]
    public async Task Should_List_And_Resend_What_The_Broker_Refused()
    {
        var refuses = true;
        var sender = new FakeSender(events => refuses ? throw new EventRefusedException("too large for the topic") : new(events.Count));
        using var host = Build(sender, NotInBackground);
        for (var pad = 1; pad <= 5; pad++) await host.Launch($"{pad}", Cancellation);
        await Outbox(host).SendAllAsync(Cancellation);
        var refused = host.Services.GetRequiredService<IRefusedEvents>();

        // The database's clock can give several the same time, so a page has to end between two of them.
        List<OutboxMessage> listed = [];
        while (await refused.ListAsync(2, listed.LastOrDefault(), Cancellation) is { Count: > 0 } page) listed.AddRange(page);
        await listed.Select(message => message.Sequence).Should().BeEquivalentTo(await host.WithContext(context => context.Set<OutboxMessage>().Select(message => message.Sequence).ToListAsync(Cancellation)));
        await listed.All(message => message is { RefusedReason: "too large for the topic", RefusedAt.Kind: DateTimeKind.Utc }).Should().BeTrue();
        await ( await refused.ListAsync(100, listed[^1], Cancellation) ).Should().BeEmpty();

        refuses = false;
        await ( await refused.ResendAsync(listed[2].EventId, Cancellation) ).Should().BeTrue();
        await ( await refused.ResendAsync(listed[2].EventId, Cancellation) ).Should().BeFalse();
        await Outbox(host).SendAllAsync(Cancellation);
        await sender.Sent.Select(message => message.Id).Should().BeEquivalentTo([listed[2].EventId]);

        await ( await refused.ResendAllAsync(Cancellation) ).Should().BeEqualTo(4);
        await Outbox(host).SendAllAsync(Cancellation);
        await sender.Sent.Select(message => message.Id).Should().BeEquivalentTo(listed.Select(message => message.EventId));
        await ( await Waiting(host) ).Should().BeEqualTo(0);
    }

    // More than are changed in one transaction, and one that waits, which isn't theirs to change.
    [Test]
    public async Task Should_Resend_Many_As_New_Ones()
    {
        using var host = Build(new FakeSender(), NotInBackground);
        await host.WithContext(context => context.Database.ExecuteSqlAsync(Database.RefusedBefore(250, TimeSpan.FromHours(1)), Cancellation));
        await host.Launch("39A", Cancellation);
        var waiting = await host.WithContext(context => context.Set<OutboxMessage>().AsNoTracking().SingleAsync(message => message.RefusedAt == null, Cancellation));
        await Store(host).FailAsync(waiting, isReported: true, Cancellation);

        await ( await host.Services.GetRequiredService<IRefusedEvents>().ResendAllAsync(Cancellation) ).Should().BeEqualTo(250);

        var messages = await host.WithContext(context => context.Set<OutboxMessage>().AsNoTracking().ToListAsync(Cancellation));
        await messages.Where(message => message.Sequence != waiting.Sequence)
                      .All(message => message is { RefusedAt: null, RefusedReason: null, ReportedAt: null, Attempts: 0 })
                      .Should()
                      .BeTrue();
        await messages.Single(message => message.Sequence == waiting.Sequence).Attempts.Should().BeEqualTo(1);
    }

    // Somebody else sends one of them again, or deletes it, after its page was read.
    [Test]
    public async Task Should_Resend_All_The_Others_When_One_Is_Changed_Meanwhile()
    {
        var other = new OtherChange();
        using var host = Build(new FakeSender(), NotInBackground, services => services.ConfigureDbContext<LaunchContext>(options => options.AddInterceptors(other)));
        await host.WithContext(context => context.Database.ExecuteSqlAsync(Database.RefusedBefore(350, TimeSpan.FromHours(1)), Cancellation));
        var refused = host.Services.GetRequiredService<IRefusedEvents>();
        var first = ( await refused.ListAsync(1, cancellationToken: Cancellation) ).Single();
        using var another = Build(new FakeSender(), NotInBackground);
        other.Make = () => Store(another).ResendRefusedAsync(first.EventId, Cancellation);

        await ( await refused.ResendAllAsync(Cancellation) ).Should().BeEqualTo(349);

        await ( other.Make is null ).Should().BeTrue();
        await ( await refused.ListAsync(cancellationToken: Cancellation) ).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Delete_What_Was_Refused_Too_Long_Ago()
    {
        using var host = Build(new FakeSender(_ => throw new EventRefusedException("too large")), NotInBackground);
        await host.WithContext(context => context.Database.ExecuteSqlAsync(Database.RefusedBefore(250, TimeSpan.FromDays(31)), Cancellation));
        await host.WithContext(context => context.Database.ExecuteSqlAsync(Database.RefusedBefore(3, TimeSpan.FromDays(29)), Cancellation));
        await host.Launch("39A", Cancellation);

        await Outbox(host).SendAllAsync(Cancellation);

        await ( await Waiting(host) ).Should().BeEqualTo(4);
        await Logs.Of(LogLevel.Information).Count(message => message.StartsWith("Deleted 250 events from the outbox", StringComparison.Ordinal)).Should().BeEqualTo(1);
    }

    // Sent again, it is an event that waits, and an instance that deletes old ones at that moment has to leave it.
    [Test]
    public async Task Should_Delete_No_Event_That_Was_Sent_Again()
    {
        using var host = Build(new FakeSender(), NotInBackground);
        await host.WithContext(context => context.Database.ExecuteSqlAsync(Database.RefusedBefore(1, TimeSpan.FromDays(31)), Cancellation));
        var store = Store(host);
        await store.ResendRefusedAsync(null, Cancellation);

        await ( await store.DeleteRefusedAsync(TimeSpan.FromDays(30), 100, Cancellation) ).Should().BeEqualTo(0);

        await ( await store.ReadAsync(10, [], Cancellation) ).Should().HaveSingleItem();
    }

    [Test]
    public async Task Should_Remember_How_Often_An_Event_Failed()
    {
        using var host = Build(new FakeSender(_ => throw new TimeoutException("the broker is away")), options => (options.SendInBackground, options.ReportAttempts, options.MaxRetryDelay) = (false, 2, TimeSpan.FromTicks(1)));
        await host.Launch("39A", Cancellation);
        // Each is another process as far as the outbox can tell, as an application that a timer starts.
        for (var run = 0; run < 4; run++)
        {
            using var process = Build(new FakeSender(_ => throw new TimeoutException("the broker is away")), options => (options.SendInBackground, options.ReportAttempts) = (false, 2));
            await Outbox(process).SendAllAsync(Cancellation);
        }

        var message = await host.WithContext(context => context.Set<OutboxMessage>().AsNoTracking().SingleAsync(Cancellation));
        await message.Attempts.Should().BeEqualTo(4);
        await message.ReportedAt!.Value.Kind.Should().BeEqualTo(DateTimeKind.Utc);
        await message.RefusedAt.Should().BeNull();
        await Logs.Of(LogLevel.Error).Single().Should().Contain($"Launched ({message.EventId}) of {Application.EventHost} can't be sent: it failed 2 times");
    }

    // The sender asks every second. Without an index it reads every refused event each time to find the few that wait behind them.
    [Test]
    public async Task Should_Find_What_Waits_Without_Reading_What_Was_Refused()
    {
        var plans = new Plans(Database);
        using var host = Build(new FakeSender(), NotInBackground, services => services.ConfigureDbContext<LaunchContext>(options => options.AddInterceptors(plans)));
        await host.WithContext(context => context.Database.ExecuteSqlAsync(Database.RefusedBefore(20_000, TimeSpan.FromDays(1)), Cancellation));
        await host.Launch("39A", Cancellation);
        await host.WithContext(context => context.Database.ExecuteSqlRawAsync(Database.CountRows("LaunchPadOutbox"), Cancellation));
        var store = Store(host);
        await store.ReadAsync(1, [], Cancellation);
        plans.Of.Clear();

        await ( await store.ReadAsync(100, [new(Application.EventHost, "Held")], Cancellation) ).Should().HaveSingleItem();

        await plans.Of.Single().Should().Contain("IX_LaunchPadOutbox_RefusedAt_Sequence");
    }

    private static void NotInBackground(OutboxOptions options) => options.SendInBackground = false;

    private static IOutboxSender Outbox(IHost host) => host.Services.GetServices<IOutboxSender>().Single();

    /// <summary>Changes something right before the next transaction begins, once.</summary>
    private sealed class OtherChange : DbTransactionInterceptor
    {
        public Func<Task>? Make { get; set; }

        public override async ValueTask<InterceptionResult<DbTransaction>> TransactionStartingAsync(DbConnection connection, TransactionStartingEventData eventData, InterceptionResult<DbTransaction> result, CancellationToken cancellationToken = default)
        {
            if (Make is not { } make) return result;
            Make = null;
            await make();
            return result;
        }
    }

    /// <summary>The plan of each query of the outbox's messages.</summary>
    private sealed class Plans(TestDatabase database) : DbCommandInterceptor
    {
        public List<string> Of { get; } = [];

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (!command.CommandText.Contains("Content", StringComparison.Ordinal) || !command.CommandText.StartsWith("SELECT", StringComparison.Ordinal)) return result;
            var query = command.CommandText;
            command.CommandText = database.Explain(query);
            List<string> plan = [];
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
            {
                do
                {
                    while (await reader.ReadAsync(cancellationToken)) plan.Add(string.Join(' ', Enumerable.Range(0, reader.FieldCount).Select(column => $"{reader.GetValue(column)}")));
                } while (await reader.NextResultAsync(cancellationToken));
            }

            command.CommandText = query;
            Of.Add(string.Join(Environment.NewLine, plan));
            return result;
        }
    }
}
