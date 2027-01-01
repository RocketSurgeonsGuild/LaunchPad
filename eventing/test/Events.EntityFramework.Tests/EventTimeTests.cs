using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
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
///     The times of the outbox and the inbox are compared with the database's clock, so what an application does with its own times doesn't reach them.
/// </summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class EventTimeTests(TestDatabase database) : OutboxTest(database)
{
    [Test]
    [Arguments("converter")]
    [Arguments("mapping")]
    [Arguments("column")]
    [Arguments("precision")]
    [Arguments("loop")]
    [Arguments("own model")]
    public Task Should_Keep_Its_Times_From_The_Applications_Rules(string rule) =>
        rule switch
        {
            "converter" => Check<Converter>(),
            "mapping" => Check<Mapping>(),
            "column" => Check<Column>(),
            "precision" => Check<Precision>(),
            "loop" => Check<Loop>(),
            _ => Check<OwnModel>(),
        };

    // An application that writes the rows itself, or asks for them, can do it with a time of its own zone. It is compared with the database's clock,
    // so it has to be the same moment and not the same digits.
    [Test]
    [NotInParallel]
    public async Task Should_Keep_The_Moment_Of_A_Local_Time()
    {
        var before = Environment.GetEnvironmentVariable("TZ");
        using var host = Build<None>(new FakeSender());
        await CreateTables<None>(host);
        try
        {
            // Or a machine whose zone is UTC would show nothing.
            Environment.SetEnvironmentVariable("TZ", "Pacific/Kiritimati");
            TimeZoneInfo.ClearCachedData();
            var utc = new DateTimeOffset(2026, 7, 4, 12, 30, 0, TimeSpan.Zero);
            var local = utc.ToLocalTime();
            if (!OperatingSystem.IsWindows()) await local.Hour.Should().BeEqualTo(2);
            await using var scope = host.Services.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<TimedContext<None>>();
            context.Add(new InboxMessage { Key = [1], Subscription = "crew", EventName = nameof(Launched), EventId = "1", HandledAt = local });
            await context.SaveChangesAsync(Cancellation);
            var handled = context.Set<InboxMessage>().AsNoTracking();

            var read = ( await handled.SingleAsync(Cancellation) ).HandledAt;

            await read.Should().BeEqualTo(utc);
            await read.Offset.Should().BeEqualTo(TimeSpan.Zero);
            await ( await handled.CountAsync(message => message.HandledAt == local, Cancellation) ).Should().BeEqualTo(1);
        }
        finally
        {
            Environment.SetEnvironmentVariable("TZ", before);
            TimeZoneInfo.ClearCachedData();
        }
    }

    // Another sender may not get it a moment before its holder stops counting on it, whatever the application's precision does to the time.
    [Test]
    public async Task Should_Not_Give_A_Lease_Away_Before_It_Ends()
    {
        using var host = Build<Precision>(new FakeSender());
        await CreateTables<Precision>(host);
        var (store, first, second) = (Store<Precision>(host), Guid.NewGuid(), Guid.NewGuid());
        await using var scope = host.Services.CreateAsyncScope();
        var leases = scope.ServiceProvider.GetRequiredService<TimedContext<Precision>>().Set<OutboxLease>();
        await store.TakeLeaseAsync(first, TimeSpan.FromMinutes(1), Cancellation);

        for (var round = 0; round < 8; round++)
        {
            // Not every database says that it is UTC, and a DateTime that doesn't is taken for local time.
            var before = new DateTimeOffset(await leases.Select(_ => DateTime.UtcNow).SingleAsync(Cancellation), TimeSpan.Zero);
            await ( await store.TakeLeaseAsync(first, TimeSpan.FromSeconds(90), Cancellation) ).Should().BeTrue();

            var ends = await leases.Select(lease => lease.ExpiresAt).SingleAsync(Cancellation);
            await ( ends - before ).Should().BeGreaterThanOrEqualTo(TimeSpan.FromSeconds(90));
            await ( await store.TakeLeaseAsync(second, TimeSpan.FromMinutes(1), Cancellation) ).Should().BeFalse();
            // Nothing is waited for: the next round is to ask at another part of a second, and the clock is the database's.
            await Task.Delay(130, Cancellation);
        }

        await leases.ExecuteUpdateAsync(set => set.SetProperty(lease => lease.ExpiresAt, _ => DateTime.UtcNow.AddSeconds(-1)), Cancellation);
        await ( await store.TakeLeaseAsync(second, TimeSpan.FromMinutes(1), Cancellation) ).Should().BeTrue();
    }

    private async Task Check<TRule>()
        where TRule : IRule
    {
        var sender = new FakeSender(events => events.Any(e => e.Name == nameof(Held)) ? throw new EventRefusedException("no") : new(events.Count));
        using var host = Build<TRule>(sender);
        await CreateTables<TRule>(host);
        var before = DateTimeOffset.UtcNow;
        await using (var scope = host.Services.CreateAsyncScope())
        {
            var events = scope.ServiceProvider.GetRequiredService<IEventPublisher>();
            await events.PublishAsync(new Launched("39A"), cancellationToken: Cancellation);
            await events.PublishAsync(new Held("weather"), cancellationToken: Cancellation);
            await scope.ServiceProvider.GetRequiredService<TimedContext<TRule>>().SaveChangesAsync(Cancellation);
        }

        await using (var scope = host.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetServices<IEventInbox<Launched>>().Single().HandleAsync(new Delivery("1", "/"), _ => new(new Done()), Cancellation);
        }

        await host.StartAsync(Cancellation);
        await Wait.Until(async () => !sender.Sent.IsEmpty && await With(context => context.Set<OutboxMessage>().AnyAsync(message => message.RefusedAt != null, Cancellation)), Cancellation);
        // While the sender has it, another doesn't get it.
        await ( await Store<TRule>(host).TakeLeaseAsync(Guid.NewGuid(), TimeSpan.FromMinutes(1), Cancellation) ).Should().BeFalse();
        await host.StopAsync(Cancellation);
        var after = DateTimeOffset.UtcNow;

        // The milliseconds of a database's clock are its own, and a container's can be a little off.
        var slack = TimeSpan.FromSeconds(2);
        var sent = sender.Sent.Single().Time;
        await sent.Should().BeGreaterThanOrEqualTo(before - TimeSpan.FromMilliseconds(1));
        await sent.Should().BeLessThanOrEqualTo(after);
        await sent.Offset.Should().BeEqualTo(TimeSpan.Zero);
        var refused = await With(context => context.Set<OutboxMessage>().AsNoTracking().SingleAsync(Cancellation));
        var handled = await With(context => context.Set<InboxMessage>().AsNoTracking().SingleAsync(Cancellation));
        foreach (var time in new[] { refused.Time, refused.RefusedAt!.Value, handled.HandledAt })
        {
            await time.Offset.Should().BeEqualTo(TimeSpan.Zero);
            await time.Should().BeGreaterThan(before - slack);
            await time.Should().BeLessThan(after + slack);
        }

        var cleaner = host.Services.GetServices<IInboxCleaner>().Single();
        await cleaner.CleanAsync(Cancellation);
        await ( await With(context => context.Set<InboxMessage>().CountAsync(Cancellation)) ).Should().BeEqualTo(1);
        var old = DateTimeOffset.UtcNow - TimeSpan.FromDays(8);
        await With(context => context.Set<InboxMessage>().ExecuteUpdateAsync(set => set.SetProperty(row => row.HandledAt, old), Cancellation));
        await cleaner.CleanAsync(Cancellation);
        await ( await With(context => context.Set<InboxMessage>().CountAsync(Cancellation)) ).Should().BeEqualTo(0);

        async Task<T> With<T>(Func<TimedContext<TRule>, Task<T>> action)
        {
            await using var scope = host.Services.CreateAsyncScope();
            return await action(scope.ServiceProvider.GetRequiredService<TimedContext<TRule>>());
        }
    }

    private IHost Build<TRule>(IEventSender sender)
        where TRule : IRule
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        builder.Logging.AddProvider(Logs);
        Application.ConfigureJson(builder.Services);
        builder.Services.AddDbContext<TimedContext<TRule>>(options => options.UseDatabase(Database.Kind, ConnectionString));
        Unchecked(builder.Services);
        builder.Services.AddOutboxEvents<TimedContext<TRule>>(Application.Describe(Application.Sends<Launched>(), Application.Sends<Held>()), (_, _) => sender);
        builder.Services.AddInboxEvent<TimedContext<TRule>, Launched>("crew", nameof(Launched));
        builder.Services.Configure<OutboxOptions>(options => (options.PollingInterval, options.MaxRetryDelay) = (TimeSpan.FromMilliseconds(20), TimeSpan.FromMilliseconds(100)));
        return builder.Build();
    }

    private static async Task CreateTables<TRule>(IHost host)
        where TRule : IRule
    {
        await using var scope = host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TimedContext<TRule>>().GetService<IRelationalDatabaseCreator>().CreateTablesAsync(Cancellation);
    }

    private static OutboxStore<TimedContext<TRule>> Store<TRule>(IHost host)
        where TRule : IRule =>
        new(host.Services.GetRequiredService<IServiceScopeFactory>(), host.Services.GetRequiredService<EventsDatabase<TimedContext<TRule>>>(), host.Services.GetRequiredService<OutboxTables>());

    // A type for each rule, as Entity Framework Core keeps the model of a context's type.
    private sealed class TimedContext<TRule>(DbContextOptions<TimedContext<TRule>> options) : DbContext(options)
        where TRule : IRule
    {
        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) => TRule.Configure(configurationBuilder);

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            foreach (var entity in modelBuilder.Model.GetEntityTypes()) entity.SetTableName($"Timed{entity.GetTableName()}");
            TRule.Configure(modelBuilder);
        }
    }

    /// <summary>What an application says about its own times: of the tables' type, and of the one they are stored as.</summary>
    private interface IRule
    {
        virtual static void Configure(ModelConfigurationBuilder builder) { }

        virtual static void Configure(ModelBuilder builder) { }
    }

    private sealed class None : IRule;

    private sealed class Converter : IRule
    {
        public static void Configure(ModelConfigurationBuilder builder)
        {
            builder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
            builder.Properties<DateTime>().HaveConversion<DateTimeToTicksConverter>();
        }
    }

    private sealed class Mapping : IRule
    {
        public static void Configure(ModelConfigurationBuilder builder)
        {
            builder.DefaultTypeMapping<DateTimeOffset>().HasConversion<DateTimeOffsetToBinaryConverter>();
            builder.Properties<DateTimeOffset>().HaveConversion<long>();
            builder.DefaultTypeMapping<DateTime>().HasConversion<DateTimeToTicksConverter>();
            builder.Properties<DateTime>().HaveConversion<long>();
        }
    }

    private sealed class Column : IRule
    {
        public static void Configure(ModelConfigurationBuilder builder)
        {
            builder.Properties<DateTimeOffset>().HaveColumnType("date");
            builder.Properties<DateTime>().HaveColumnType("date");
        }
    }

    private sealed class Precision : IRule
    {
        public static void Configure(ModelConfigurationBuilder builder)
        {
            builder.Properties<DateTimeOffset>().HavePrecision(0);
            builder.Properties<DateTime>().HavePrecision(0);
        }
    }

    private sealed class Loop : IRule
    {
        public static void Configure(ModelBuilder builder)
        {
            foreach (var property in builder.Model.GetEntityTypes().SelectMany(entity => entity.GetProperties()).Where(property => property.ClrType == typeof(DateTimeOffset) || property.ClrType == typeof(DateTimeOffset?)))
            {
                property.SetValueConverter(new DateTimeOffsetToBinaryConverter());
            }
        }
    }

    private sealed class OwnModel : IRule
    {
        public static void Configure(ModelBuilder builder)
        {
            builder.Entity<OutboxLease>().Property(lease => lease.ExpiresAt).HasConversion<string>();
            builder.Entity<InboxMessage>().Property(message => message.HandledAt).HasPrecision(0).HasColumnName("At");
        }
    }
}
