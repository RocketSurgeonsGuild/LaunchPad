using System.Diagnostics;
using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;
using Rocket.Surgery.LaunchPad.Tests;

#pragma warning disable CA2025 // Every task that uses a host is awaited before the host is disposed

namespace Events.EntityFramework.Tests;

/// <summary>
///     An event is recorded with the changes of its handler, and handled once. <c>InboxHostTests</c> of <c>Events.AzureServiceBus.Tests</c> proves the
///     same through a broker, the mediator and two applications.
/// </summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class InboxTests(TestDatabase database) : InboxTest(database)
{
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
        using var host = Build(
            services => services
                       .AddInboxEvent<LaunchContext, Launched>("audit", nameof(Launched))
                       // Its name and that of the event together have the same letters as those above.
                       .AddInboxEvent<LaunchContext, Launched>("auditLaun", "ched")
                       .AddInboxEvent<LaunchContext, Launched>("audi", "tLaunched")
        );
        var longest = new string('x', 10_000);
        (string Id, string? Source, string Subscription)[] events =
        [
            ("1", Source, Control), ("1", Source, "audit"), ("1", Source, "auditLaun"), ("1", Source, "audi"), ("1", null, Control), ("1", "", Control), ("1", "/mission.control", Control), ("a", Source, Control), ("A", Source, Control),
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

    // The time a handler may take ends while it finishes, or the application stops.
    [Test]
    public async Task Should_Commit_What_Is_Done_When_The_Caller_Is_Gone()
    {
        using var host = Build();
        using var caller = new CancellationTokenSource();
        await using var scope = host.Services.CreateAsyncScope();

        await Inbox<Launched>(scope).HandleAsync(
            new Delivery("1", Source),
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

    // A behavior around the inbox can write to the same context, whose connection the application can keep open.
    [Test]
    public async Task Should_Let_Go_Of_The_Context_After_An_Event()
    {
        using var host = Build();
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
        await context.Database.OpenConnectionAsync(Cancellation);

        await Inbox<Launched>(scope).HandleAsync(new Delivery("1", Source), token => new(Launch("39A")(context, token)), Cancellation);
        await Launch("40")(context, Cancellation);
        await Inbox<Launched>(scope).HandleAsync(new Delivery("2", Source), token => new(Launch("41")(context, token)), Cancellation);

        await ( await Pads(host) ).Should().BeEquivalentTo(["39A", "40", "41"]);
        await ( await Handled(host) ).Should().BeEqualTo(2);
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
        using var spans = new Spans();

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

    // Text has a length, though the columns are only there to be read and the key tells events apart, and a time is a number.
    [Test]
    public async Task Should_Follow_The_Conventions_Of_The_Applications_Model()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Services.AddDbContext<ShortContext>(options => options.UseDatabase(Database.Kind, ConnectionString));
        Unchecked(builder.Services);
        builder.Services.AddInboxEvent<ShortContext, Launched>(Control, nameof(Launched));
        using var host = builder.Build();
        await using (var scope = host.Services.CreateAsyncScope()) await scope.ServiceProvider.GetRequiredService<ShortContext>().GetService<IRelationalDatabaseCreator>().CreateTablesAsync(Cancellation);
        // The pair of the emoji is where the text is cut.
        var source = "/234567\U0001F680-one";
        var runs = 0;

        foreach (var from in (string[])[source, source, "/234567\U0001F680-two"])
        {
            await using var scope = host.Services.CreateAsyncScope();
            await Inbox<Launched>(scope).HandleAsync(new Delivery("1", from), _ => { runs++; return new(new Done()); }, Cancellation);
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

    [Test]
    public async Task Should_Say_What_To_Do_With_A_Context_The_Application_Did_Not_Register()
    {
        using var host = Build(services => services.AddScoped(_ => new LaunchContext(new DbContextOptionsBuilder<LaunchContext>().UseDatabase(Database.Kind, ConnectionString).Options)));

        await Assert.That(() => Receive(host, "1", Launch("39A"))).Throws<InvalidOperationException>().WithMessageContaining("register it with AddDbContext, under its own type");
    }

    // The outcome doesn't tell a repeat from an event that was handled now. Other tests count at the same time, so it has a subscription of its own.
    [Test]
    public async Task Should_Count_A_Repeat()
    {
        var subscription = $"{Guid.NewGuid()}";
        using var metrics = new EventMetrics();
        using var host = Build(services => services.AddInboxEvent<LaunchContext, Launched>(subscription, nameof(Launched)));

        for (var i = 0; i < 3; i++) await Receive(host, "1", Launch("39A"), subscription: subscription);

        await metrics.Counted("launchpad.events.repeats").Where(count => count.Contains(subscription)).Should().BeEquivalentTo([$"{nameof(Launched)} {subscription}: 2"]);
    }

    [Test]
    public async Task Should_Register_An_Event_Of_A_Subscription_Once()
    {
        using var host = Build(services => services.AddInboxEvent<LaunchContext, Launched>(Control, nameof(Launched)));
        await using var scope = host.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetServices<IEventInbox<Launched>>().Should().HaveSingleItem();
        await host.Services.GetServices<IInboxCleaner>().Should().HaveSingleItem();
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
}
