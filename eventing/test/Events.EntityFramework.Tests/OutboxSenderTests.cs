using System.Diagnostics;
using System.Transactions;
using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;
using Rocket.Surgery.LaunchPad.Events.EntityFramework;
using Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.EntityFramework.Tests;

/// <summary>
///     The instance that holds the lease sends every committed event at least once, whatever happens to the broker, the database or itself.
/// </summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class OutboxSenderTests(TestDatabase database) : OutboxTest(database)
{
    [Test]
    public async Task Should_Not_Warn_Of_A_Database_LaunchPad_Is_Tested_On()
    {
        using var host = Build(new FakeSender(), services: Checked);

        await host.Services.GetRequiredService<EventsDatabase<LaunchContext>>().EnsureAsync(Cancellation);

        await Untested.Should().BeEmpty();
    }

    // It takes two transactions of its own, which it couldn't have in that of whoever asks first.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Check_The_Database_Outside_The_Transaction_It_Is_First_Used_In(bool retries)
    {
        SkipSqlite("has no support for System.Transactions");
        using var host = Build(
            new FakeSender(),
            services: services =>
            {
                Checked(services);
                services.ConfigureDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, ConnectionString, retries: retries));
            }
        );
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();

        await context.Database.CreateExecutionStrategy()
                     .ExecuteAsync(
                          async () =>
                          {
                              using var ambient = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
                              context.Launches.Add(new() { Pad = "39A" });
                              await context.SaveChangesAsync(Cancellation);
                              await host.Services.GetRequiredService<EventsDatabase<LaunchContext>>().EnsureAsync(Cancellation);
                              ambient.Complete();
                          }
                      );

        await ( await host.WithContext(c => c.Launches.CountAsync(Cancellation)) ).Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Send_An_Event_Once_It_Is_Committed_And_Delete_It()
    {
        SkipSqlite("has one writer at a time, so no other transaction is committed while one is open, as SqliteTests has it");
        var sender = new FakeSender();
        using var host = Build(sender);
        await host.StartAsync(Cancellation);

        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
        await using var transaction = await context.Database.BeginTransactionAsync(Cancellation);
        await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched("39A"), cancellationToken: Cancellation);
        await context.SaveChangesAsync(Cancellation);
        await host.Launch("40", Cancellation);
        await Wait.Until(() => !sender.Sent.IsEmpty, Cancellation);
        // The first event has the lower number and is still open: the one after it goes ahead, and it isn't passed over for good.
        await sender.SentJson.Should().BeEquivalentTo(["""{"pad":"40"}"""]);
        await transaction.CommitAsync(Cancellation);

        await Wait.Until(() => sender.Sent.Count > 1, Cancellation);
        await Wait.Until(async () => await Waiting(host) == 0, Cancellation);
        await host.StopAsync(Cancellation);
        await sender.SentJson.Should().BeEquivalentTo(["""{"pad":"40"}""", """{"pad":"39A"}"""], CollectionOrdering.Matching);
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
            await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Held("weather"), cancellationToken: Cancellation);
            await scope.ServiceProvider.GetRequiredService<LaunchContext>().SaveChangesAsync(Cancellation);
        }

        await host.StartAsync(Cancellation);
        await Wait.Until(() => !sender.Sent.IsEmpty, Cancellation);
        await Wait.Until(async () => await Waiting(host) == 10, Cancellation);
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
        await Wait.Until(async () => await Waiting(host) == 1, Cancellation);
        await sender.SentJson.Should().BeEquivalentTo(["""{"pad":"39A"}""", """{"pad":"40"}"""], CollectionOrdering.Matching);
        var refused = await host.WithContext(context => context.Set<OutboxMessage>().AsNoTracking().SingleAsync(Cancellation));
        await refused.RefusedReason.Should().BeEqualTo("too large for the topic");
        await refused.RefusedAt.HasValue.Should().BeTrue();
        await Logs.Of(LogLevel.Error).Count().Should().BeEqualTo(1);
        await host.StopAsync(Cancellation);
    }

    // What the broker has taken isn't sent again only because the database could not be told.
    [Test]
    public async Task Should_Not_Send_Again_What_It_Could_Not_Delete()
    {
        var sender = new FakeSender();
        using var host = Build(sender);
        await host.WithContext(
            context => context.Database.ExecuteSqlRawAsync(Database.RefuseDeletes("LaunchPadOutbox"), Cancellation)
        );
        await host.Launch("39A", Cancellation);
        await host.StartAsync(Cancellation);
        await Wait.Until(() => Logs.Of(LogLevel.Error).Count(message => message.StartsWith("The outbox of", StringComparison.Ordinal)) > 3, Cancellation);

        await host.WithContext(context => context.Database.ExecuteSqlRawAsync(Database.AllowDeletes("LaunchPadOutbox"), Cancellation));
        await Wait.Until(async () => await Waiting(host) == 0, Cancellation);
        await host.StopAsync(Cancellation);

        await sender.Sent.Count.Should().BeEqualTo(1);
    }

    // The application's transaction is open for longer than the lease lasts, and a request before it left its connection serializable.
    [Test]
    public async Task Should_Not_Wait_For_A_Transaction_That_Is_Open()
    {
        SkipSqlite("has one writer at a time, so the sender waits for a transaction that is open");
        var sender = new FakeSender();
        // Counts on connections of its own: on one that was left serializable the test itself would wait, and the sender for the test.
        using var counter = Build(new FakeSender());
        // So that the sender gets a connection the application had.
        ConnectionString = Database.WithConnections(ConnectionString, 3);
        using var host = Build(sender);
        await using var open = host.Services.CreateAsyncScope();
        var context = open.ServiceProvider.GetRequiredService<LaunchContext>();
        await using var transaction = await context.Database.BeginTransactionAsync(Cancellation);
        for (var i = 0; i < 60; i++)
        {
            // Among the others, on the same pages.
            await host.Launch($"{i}", Cancellation);
            await open.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched("open"), cancellationToken: Cancellation);
            await context.SaveChangesAsync(Cancellation);
        }

        // At once, so that they are two connections.
        var begun = new[] { new TaskCompletionSource(), new TaskCompletionSource() };
        await Task.WhenAll(begun.Select(one => host.WithContext(async other =>
        {
            await using var serializable = await other.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, Cancellation);
            one.SetResult();
            await Task.WhenAll(begun.Select(each => each.Task)).WaitAsync(Wait.Limit, Cancellation);
            await serializable.CommitAsync(Cancellation);
            return 0;
        })));
        await host.StartAsync(Cancellation);
        await Wait.Until(async () => await Waiting(counter) == 0, Cancellation);
        await sender.Sent.Count.Should().BeEqualTo(60);

        await transaction.CommitAsync(Cancellation);
        await Wait.Until(async () => await Waiting(counter) == 0 && sender.Sent.Count == 120, Cancellation);
        await host.StopAsync(Cancellation);
    }

    [Test]
    public async Task Should_Wait_For_The_Database()
    {
        var sender = new FakeSender();
        using var host = Build(sender);
        await host.WithContext(context => context.Database.ExecuteSqlRawAsync(Database.RenameTable("LaunchPadOutboxLease", "elsewhere"), Cancellation));
        await host.StartAsync(Cancellation);
        await Wait.Until(() => Logs.Of(LogLevel.Error).Any(message => message.StartsWith("The outbox of", StringComparison.Ordinal)), Cancellation);
        await host.Launch("39A", Cancellation);

        await host.WithContext(context => context.Database.ExecuteSqlRawAsync(Database.RenameTable("elsewhere", "LaunchPadOutboxLease"), Cancellation));

        await Wait.Until(() => !sender.Sent.IsEmpty, Cancellation);
        await host.StopAsync(Cancellation);
    }

    // A server that takes over from one that failed can lack its last rows, and give their numbers to the next events. The sender still has to
    // delete, or set aside, what it had from the first one.
    [Test]
    public async Task Should_Leave_An_Event_Alone_That_Has_The_Number_Of_Another()
    {
        using var host = Build(new FakeSender());
        await host.Launch("39A", Cancellation);
        var store = Store(host);
        var next = await host.WithContext(context => context.Set<OutboxMessage>().AsNoTracking().SingleAsync(Cancellation));
        var sent = new OutboxMessage
        {
            Sequence = next.Sequence,
            EventHost = next.EventHost,
            EventName = next.EventName,
            EventId = $"{Guid.NewGuid()}",
            Time = next.Time,
            Content = next.Content,
        };

        await store.DeleteAsync([sent], Cancellation);
        await store.RefuseAsync(sent, "too large", Cancellation);
        await ( await store.ReadAsync(10, [], Cancellation) ).Should().HaveSingleItem();

        await store.DeleteAsync([next], Cancellation);
        await ( await Waiting(host) ).Should().BeEqualTo(0);
    }

    // SqlClient says that a query failed when it was cancelled, and an application that stops is not a database that can't be reached.
    [Test]
    [Arguments("UPDATE \"LaunchPadOutboxLease\" SET \"ExpiresAt\" = \"ExpiresAt\"")]
    [Arguments("UPDATE \"LaunchPadInbox\" SET \"HandledAt\" = \"HandledAt\"")]
    public async Task Should_Not_Report_A_Query_It_Cancels_When_It_Stops(string locks)
    {
        SkipSqlite("cancels no statement that runs");
        using var first = Build(new FakeSender());
        await first.Launch("39A", Cancellation);
        await first.StartAsync(Cancellation);
        await Wait.Until(async () => await Waiting(first) == 0, Cancellation);
        await first.StopAsync(Cancellation);
        await first.WithContext(context => context.Database.ExecuteSqlAsync(Database.HandledBefore(1, TimeSpan.FromDays(365), "old"), Cancellation));

        await using var scope = first.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
        await using var transaction = await context.Database.BeginTransactionAsync(Cancellation);
        await context.Database.ExecuteSqlRawAsync(locks, Cancellation);
        using var host = Build(new FakeSender(), services: services => services.AddInboxEvent<LaunchContext, Launched>("crew", nameof(Launched)));
        await host.StartAsync(Cancellation);
        string[] problems() => [.. Logs.Of(LogLevel.Error), .. Logs.Of(LogLevel.Warning)];
        await Wait.Until(async () => problems() is not [] || await Database.WaitingForALock(ConnectionString, Cancellation) is { }, Cancellation);
        await problems().Should().BeEmpty();

        await host.StopAsync(Cancellation);

        await problems().Should().BeEmpty();
    }

    // As an application configures a real database.
    [Test]
    public async Task Should_Work_With_A_Pooled_Context_That_Retries()
    {
        var sender = new FakeSender();
        var builder = Host.CreateEmptyApplicationBuilder(new());
        // Its host's events are registered before the context, as a joint of a library can.
        builder.Services.AddOutboxEvent<LaunchContext, Launched>(Application.EventHost, nameof(Launched), _ => sender);
        builder.Services.AddDbContextPool<LaunchContext>(options => options.UseDatabase(Database.Kind, ConnectionString, retries: true));
        Application.ConfigureJson(builder.Services);
        using var host = builder.Build();
        for (var i = 0; i < 5; i++) await host.Launch($"{i}", Cancellation);

        await host.StartAsync(Cancellation);
        await Wait.Until(async () => await Waiting(host) == 0, Cancellation);
        await host.StopAsync(Cancellation);

        await sender.Sent.Count.Should().BeEqualTo(5);
    }

    // Many applications give every string a length. What the broker says about an event, and the trace state of whoever called, can be longer.
    [Test]
    public async Task Should_Go_On_When_The_Applications_Model_Has_Short_Strings()
    {
        var sender = new FakeSender(events => events.Any(e => e.Name == nameof(Launched)) ? throw new EventRefusedException("No\0" + new string('x', 300)) : new(events.Count));
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Logging.AddProvider(Logs);
        Application.ConfigureJson(builder.Services);
        builder.Services.AddDbContext<ShortContext>(options => options.UseDatabase(Database.Kind, ConnectionString));
        builder.Services.AddOutboxEvent<ShortContext, Launched>(Application.EventHost, nameof(Launched), _ => sender);
        builder.Services.AddOutboxEvent<ShortContext, Held>(Application.EventHost, nameof(Held), _ => sender);
        builder.Services.Configure<OutboxOptions>(options => (options.PollingInterval, options.MaxRetryDelay) = (TimeSpan.FromMilliseconds(20), TimeSpan.FromMilliseconds(100)));
        using var host = builder.Build();
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ShortContext>();
        await context.GetService<IRelationalDatabaseCreator>().CreateTablesAsync(Cancellation);

        using (var request = new Activity("request").SetIdFormat(ActivityIdFormat.W3C))
        {
            request.TraceStateString = $"a={new string('x', 150)},b={new string('y', 150)}";
            request.Start();
            var events = scope.ServiceProvider.GetRequiredService<IEventPublisher>();
            await events.PublishAsync(new Launched("39A"), cancellationToken: Cancellation);
            await events.PublishAsync(new Held("weather"), cancellationToken: Cancellation);
            await context.SaveChangesAsync(Cancellation);
        }

        await host.StartAsync(Cancellation);
        await Wait.Until(() => !sender.Sent.IsEmpty, Cancellation);
        await host.StopAsync(Cancellation);

        // A part of a trace state would say something else, so there is none.
        await sender.Sent.Single().TraceState.Should().BeNull();
        await sender.Sent.Single().TraceParent.Should().NotBeNull();
        var refused = await context.Set<OutboxMessage>().AsNoTracking().SingleAsync(Cancellation);
        await refused.RefusedAt.HasValue.Should().BeTrue();
        await refused.RefusedReason!.Should().BeEqualTo("No\uFFFD" + new string('x', 253));
    }

    // The sender is another process than the one that published, and is killed with an event sent that it could not delete.
    [Test]
    public async Task Should_Send_Every_Committed_Event_When_The_Sender_Is_Killed()
    {
        const int hangAfter = 4;
        // Longer than the test, which ends it when the first is gone.
        var lease = TimeSpan.FromMinutes(5);
        using var publisher = Build(new FakeSender());
        var committed = new List<string>();
        for (var i = 0; i < 100; i++)
        {
            await using var scope = publisher.Services.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
            await using var transaction = await context.Database.BeginTransactionAsync(Cancellation);
            await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched($"{i}"), cancellationToken: Cancellation);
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

        // Both are there before either sends: how long a process takes to start is no part of the test, and the lease doesn't end meanwhile.
        await using var first = SenderProcess.Start(Database.Kind, ConnectionString, lease, hangAfter);
        await using var second = SenderProcess.Start(Database.Kind, ConnectionString, lease);
        await Task.WhenAll(first.IsReady(Cancellation), second.IsReady(Cancellation));

        await first.Send();
        await first.Until(async () => await Received() >= hangAfter * RecordingSender.EventsPerSend, Cancellation);
        await second.Send();
        // While the first holds the lease, the second is refused it and sends nothing before it asks again.
        await second.Until(() => Task.FromResult(second.Refusals > 1), Cancellation);
        await ( await Received() ).Should().BeEqualTo(hangAfter * RecordingSender.EventsPerSend);
        await first.Kill();
        await publisher.WithContext(context => context.Set<OutboxLease>().ExecuteUpdateAsync(set => set.SetProperty(held => held.ExpiresAt, _ => DateTime.UtcNow.AddSeconds(-1)), Cancellation));
        await second.Until(async () => await Waiting(publisher) == 0, Cancellation);
        await second.Kill();

        var all = await publisher.WithContext(context => context.Received.AsNoTracking().ToListAsync(Cancellation));
        await all.Select(r => r.EventId).Distinct().Should().BeEquivalentTo(committed);
        // What the killed process sent last came again, and nothing else.
        var again = all.GroupBy(r => r.EventId).Where(group => group.Count() > 1).Select(group => group.Key);
        await again.Should().BeEquivalentTo(all.Where(r => r.Process == first.Id && r.Send == hangAfter).Select(r => r.EventId));
        await all.Select(r => r.Process).Distinct().Count().Should().BeEqualTo(2);

        async Task<int> Received() => await publisher.WithContext(context => context.Received.CountAsync(Cancellation));
    }

    private sealed class ShortContext(DbContextOptions<ShortContext> options) : DbContext(options)
    {
        // Beside the tables of the test's other application.
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            foreach (var entity in modelBuilder.Model.GetEntityTypes()) entity.SetTableName($"Short{entity.GetTableName()}");
        }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) => configurationBuilder.Properties<string>().HaveMaxLength(256);
    }
}
