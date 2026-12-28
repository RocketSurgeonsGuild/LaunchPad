using System.Diagnostics;

using EntityFramework.Events.Tests.Sender;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.EntityFramework.Events;
using Rocket.Surgery.LaunchPad.Events;

namespace EntityFramework.Events.Tests;

/// <summary>
///     The instance that holds the lease sends every committed event at least once, whatever happens to the broker, the database or itself.
/// </summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
public class OutboxSenderTests(PostgreSql postgreSql) : OutboxTest(postgreSql)
{
    [Test]
    public async Task Should_Send_An_Event_Once_It_Is_Committed_And_Delete_It()
    {
        var sender = new FakeSender();
        using var host = Build(sender);
        await host.StartAsync(Cancellation);

        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
        await using var transaction = await context.Database.BeginTransactionAsync(Cancellation);
        await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched("39A"), Cancellation);
        await context.SaveChangesAsync(Cancellation);
        await host.Launch("40", Cancellation);
        await HostExtensions.Until(() => !sender.Sent.IsEmpty, Cancellation);
        // The first event has the lower number and is still open: the one after it goes ahead, and it isn't passed over for good.
        await sender.SentJson.Should().BeEquivalentTo(["""{"pad":"40"}"""]);
        await transaction.CommitAsync(Cancellation);

        await HostExtensions.Until(() => sender.Sent.Count > 1, Cancellation);
        await HostExtensions.Until(async () => await Waiting(host) == 0, Cancellation);
        await host.StopAsync(Cancellation);
        await sender.SentJson.Should().BeEquivalentTo(["""{"pad":"40"}""", """{"pad":"39A"}"""], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Send_What_Fits_And_Then_The_Rest()
    {
        var sender = new FakeSender(events => new(Math.Min(events.Count, 3)));
        using var host = Build(sender, options => options.BatchSize = 7);
        for (var i = 0; i < 20; i++) await host.Launch($"{i}", Cancellation);

        await host.StartAsync(Cancellation);
        await HostExtensions.Until(async () => await Waiting(host) == 0, Cancellation);
        await host.StopAsync(Cancellation);

        await sender.SentJson.Should().BeEquivalentTo(Enumerable.Range(0, 20).Select(i => $$"""{"pad":"{{i}}"}"""), CollectionOrdering.Matching);
    }

    // However long the broker is away, the events are none the worse for it.
    [Test]
    public async Task Should_Keep_Every_Event_While_The_Broker_Is_Away()
    {
        var failures = 0;
        var sender = new FakeSender(events => Interlocked.Increment(ref failures) <= 12 ? throw new TimeoutException("the broker is away") : new(events.Count));
        using var host = Build(sender);
        for (var i = 0; i < 5; i++) await host.Launch($"{i}", Cancellation);

        await host.StartAsync(Cancellation);
        await HostExtensions.Until(async () => await Waiting(host) == 0, Cancellation);
        await host.StopAsync(Cancellation);

        await sender.Sent.Select(e => e.Id).Distinct().Count().Should().BeEqualTo(5);
        await sender.Sent.Count.Should().BeEqualTo(5);
        await Logs.Of(LogLevel.Error).Should().BeEmpty();
    }

    // A topic that is missing says nothing about the events of another topic.
    [Test]
    public async Task Should_Send_Other_Events_While_One_Can_Not_Be_Sent()
    {
        var sender = new FakeSender(events => events[0].Name == nameof(Launched) ? throw new InvalidOperationException("no such topic") : new(events.Count));
        using var host = Build(sender, options => options.BatchSize = 5);
        for (var i = 0; i < 10; i++) await host.Launch($"{i}", Cancellation);
        await using (var scope = host.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Held("weather"), Cancellation);
            await scope.ServiceProvider.GetRequiredService<LaunchContext>().SaveChangesAsync(Cancellation);
        }

        await host.StartAsync(Cancellation);
        await HostExtensions.Until(() => !sender.Sent.IsEmpty, Cancellation);
        await HostExtensions.Until(async () => await Waiting(host) == 10, Cancellation);
        await host.StopAsync(Cancellation);

        await sender.SentJson.Should().BeEquivalentTo(["""{"reason":"weather"}"""]);
        await ( await host.WithContext(context => context.Set<OutboxMessage>().CountAsync(m => m.RefusedAt != null, Cancellation)) ).Should().BeEqualTo(0);
    }

    [Test]
    public async Task Should_Set_Only_A_Refused_Event_Aside()
    {
        var sender = new FakeSender(
            events => System.Text.Encoding.UTF8.GetString(events[0].Content.Span).Contains("too large", StringComparison.Ordinal)
                ? throw new EventRefusedException("too large for the topic")
                // As a broker's client packs a request: up to the event that doesn't fit.
                : new(events.TakeWhile(e => !System.Text.Encoding.UTF8.GetString(e.Content.Span).Contains("too large", StringComparison.Ordinal)).Count())
        );
        using var host = Build(sender);
        foreach (var pad in new[] { "39A", "too large", "40" }) await host.Launch(pad, Cancellation);

        await host.StartAsync(Cancellation);
        await HostExtensions.Until(async () => await Waiting(host) == 1, Cancellation);
        await sender.SentJson.Should().BeEquivalentTo(["""{"pad":"39A"}""", """{"pad":"40"}"""], CollectionOrdering.Matching);
        var refused = await host.WithContext(context => context.Set<OutboxMessage>().AsNoTracking().SingleAsync(Cancellation));
        await refused.RefusedReason.Should().BeEqualTo("too large for the topic");
        await refused.RefusedAt.HasValue.Should().BeTrue();
        await Logs.Of(LogLevel.Error).Count().Should().BeEqualTo(1);
        await host.StopAsync(Cancellation);
    }

    // As while a new version of the application replaces the old one, which still holds the lease.
    [Test]
    public async Task Should_Leave_An_Event_It_Does_Not_Know()
    {
        var sender = new FakeSender();
        using var newer = Build(new FakeSender(), services: services => services.AddOutboxEvent<LaunchContext, Launched>("Tests.NewEvents", nameof(Launched), _ => new FakeSender()));
        using var older = Build(sender);
        await newer.Launch("39A", Cancellation);

        await older.StartAsync(Cancellation);
        await HostExtensions.Until(async () => await Waiting(older) == 1, Cancellation);
        await HostExtensions.Until(() => Logs.Of(LogLevel.Warning).Any(), Cancellation);
        await older.StopAsync(Cancellation);

        await sender.Sent.Count.Should().BeEqualTo(1);
        await Logs.Of(LogLevel.Warning).First().Should().Contain("Tests.NewEvents");
        await newer.StartAsync(Cancellation);
        await HostExtensions.Until(async () => await Waiting(newer) == 0, Cancellation);
        await newer.StopAsync(Cancellation);
    }

    // What the broker has taken isn't sent again only because the database could not be told.
    [Test]
    public async Task Should_Not_Send_Again_What_It_Could_Not_Delete()
    {
        var sender = new FakeSender();
        using var host = Build(sender);
        await host.WithContext(
            context => context.Database.ExecuteSqlRawAsync(
                """
                CREATE FUNCTION refuse() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'no'; END $$;
                CREATE TRIGGER refuse BEFORE DELETE ON "LaunchPadOutbox" FOR EACH ROW EXECUTE FUNCTION refuse();
                """,
                Cancellation
            )
        );
        await host.Launch("39A", Cancellation);
        await host.StartAsync(Cancellation);
        await HostExtensions.Until(() => Logs.Of(LogLevel.Error).Count(message => message.StartsWith("The outbox of", StringComparison.Ordinal)) > 3, Cancellation);

        await host.WithContext(context => context.Database.ExecuteSqlRawAsync("""DROP TRIGGER refuse ON "LaunchPadOutbox";""", Cancellation));
        await HostExtensions.Until(async () => await Waiting(host) == 0, Cancellation);
        await host.StopAsync(Cancellation);

        await sender.Sent.Count.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Wait_For_The_Database()
    {
        var sender = new FakeSender();
        using var host = Build(sender);
        await host.WithContext(context => context.Database.ExecuteSqlRawAsync("""ALTER TABLE "LaunchPadOutboxLease" RENAME TO elsewhere;""", Cancellation));
        await host.StartAsync(Cancellation);
        await HostExtensions.Until(() => Logs.Of(LogLevel.Error).Any(message => message.StartsWith("The outbox of", StringComparison.Ordinal)), Cancellation);
        await host.Launch("39A", Cancellation);

        await host.WithContext(context => context.Database.ExecuteSqlRawAsync("""ALTER TABLE elsewhere RENAME TO "LaunchPadOutboxLease";""", Cancellation));

        await HostExtensions.Until(() => !sender.Sent.IsEmpty, Cancellation);
        await host.StopAsync(Cancellation);
    }

    [Test]
    public async Task Should_Finish_What_It_Is_Sending_When_It_Stops()
    {
        var (started, finish) = (new TaskCompletionSource(), new TaskCompletionSource());
        var sender = new FakeSender(
            async events =>
            {
                started.SetResult();
                await finish.Task;
                return events.Count;
            }
        );
        using var host = Build(sender);
        await host.Launch("39A", Cancellation);
        await host.StartAsync(Cancellation);
        await started.Task.WaitAsync(Cancellation);

        var stopped = host.StopAsync(Cancellation);
        await Task.Delay(100, Cancellation);
        await stopped.IsCompleted.Should().BeFalse();
        finish.SetResult();
        await stopped;

        using var other = Build(new FakeSender());
        await ( await Waiting(other) ).Should().BeEqualTo(0);
    }

    // As an application configures a real database.
    [Test]
    public async Task Should_Work_With_A_Pooled_Context_That_Retries()
    {
        var sender = new FakeSender();
        var builder = Host.CreateEmptyApplicationBuilder(new());
        // Its host's events are registered before the context, as a joint of a library can.
        builder.Services.AddOutboxEvent<LaunchContext, Launched>(Application.EventHost, nameof(Launched), _ => sender);
        builder.Services.AddDbContextPool<LaunchContext>(options => options.UseNpgsql(ConnectionString, npgsql => npgsql.EnableRetryOnFailure()));
        Application.ConfigureJson(builder.Services);
        using var host = builder.Build();
        for (var i = 0; i < 5; i++) await host.Launch($"{i}", Cancellation);

        await host.StartAsync(Cancellation);
        await HostExtensions.Until(async () => await Waiting(host) == 0, Cancellation);
        await host.StopAsync(Cancellation);

        await sender.Sent.Count.Should().BeEqualTo(5);
    }

    // The transport's own timeouts have to fit, or another instance sends while this one still does.
    [Test]
    public async Task Should_Not_Start_When_A_Send_Can_Outlast_The_Lease()
    {
        using var host = Build(new FakeSender { MaxSendDuration = TimeSpan.FromSeconds(126) }, options => options.LeaseDuration = TimeSpan.FromSeconds(20));

        var thrown = await Assert.That(async () => await host.StartAsync(Cancellation)).Throws<InvalidOperationException>();

        await thrown!.Message.Should().Contain("00:02:06").And.Contain("00:00:20");
    }

    [Test]
    public async Task Should_Not_Start_On_Another_Database()
    {
        using var host = Build(
            new FakeSender(),
            services: services => services.AddScoped(_ => new LaunchContext(new DbContextOptionsBuilder<LaunchContext>().UseSqlite("DataSource=:memory:").Options))
        );

        var thrown = await Assert.That(async () => await host.StartAsync(Cancellation)).Throws<NotSupportedException>();

        await thrown!.Message.Should().Contain("PostgreSQL").And.Contain("Sqlite");
    }

    // The sender is another process than the one that published, and is killed with an event sent that it could not delete.
    [Test]
    public async Task Should_Send_Every_Committed_Event_When_The_Sender_Is_Killed()
    {
        const int hangAfter = 4;
        var lease = TimeSpan.FromSeconds(3);
        using var publisher = Build(new FakeSender());
        var committed = new List<string>();
        for (var i = 0; i < 100; i++)
        {
            await using var scope = publisher.Services.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
            await using var transaction = await context.Database.BeginTransactionAsync(Cancellation);
            await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched($"{i}"), Cancellation);
            await context.SaveChangesAsync(Cancellation);
            var id = context.ChangeTracker.Entries<OutboxMessage>().Single().Entity.EventId;
            if (i % 5 == 4)
            {
                await transaction.RollbackAsync(Cancellation);
            }
            else
            {
                await transaction.CommitAsync(Cancellation);
                committed.Add(id);
            }
        }

        using var first = Start(lease, hangAfter);
        await HostExtensions.Until(async () => await Received(hangAfter * RecordingSender.EventsPerSend), Cancellation);
        var second = Start(lease, int.MaxValue);
        try
        {
            // The first still holds the lease, so the second sends nothing.
            await Task.Delay(500, Cancellation);
            await ( await publisher.WithContext(context => context.Received.CountAsync(Cancellation)) ).Should().BeEqualTo(hangAfter * RecordingSender.EventsPerSend);
            first.Kill();
            await first.WaitForExitAsync(Cancellation);
            await HostExtensions.Until(async () => await Waiting(publisher) == 0, Cancellation);
        }
        finally
        {
            second.Kill();
            await second.WaitForExitAsync(CancellationToken.None);
            second.Dispose();
        }

        var received = await publisher.WithContext(context => context.Received.AsNoTracking().ToListAsync(Cancellation));
        await received.Select(r => r.EventId).Distinct().Should().BeEquivalentTo(committed);
        // What the killed process sent last came again, and nothing else.
        var again = received.GroupBy(r => r.EventId).Where(group => group.Count() > 1).Select(group => group.Key);
        await again.Should().BeEquivalentTo(received.Where(r => r.Process == first.Id && r.Send == hangAfter).Select(r => r.EventId));
        await received.Select(r => r.Process).Distinct().Count().Should().BeEqualTo(2);

        async Task<bool> Received(int count) => await publisher.WithContext(context => context.Received.CountAsync(Cancellation)) >= count;
    }

    private Process Start(TimeSpan lease, int hangAfter)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath is { } path && Path.GetFileNameWithoutExtension(path) == "dotnet" ? path : "dotnet") { UseShellExecute = false };
        foreach (var argument in new[] { typeof(LaunchContext).Assembly.Location, ConnectionString, lease.ToString(), $"{hangAfter}" }) start.ArgumentList.Add(argument);
        return Process.Start(start)!;
    }
}
