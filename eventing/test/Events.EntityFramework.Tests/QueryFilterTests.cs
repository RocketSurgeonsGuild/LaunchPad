using System.Collections.Concurrent;
using System.Linq.Expressions;

using Events.EntityFramework.Tests.Sender;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;
using Rocket.Surgery.LaunchPad.Events.EntityFramework;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.EntityFramework.Tests;

/// <summary>
///     An application can give every entity of its DbContext a query filter, for tenants or for what is deleted only for its users. The one here
///     hides every row there is, so whatever LaunchPad asks its own tables without leaving the filters out finds nothing.
///     <see cref="EventsDatabaseTests" /> has the check of the database.
/// </summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class QueryFilterTests(TestDatabase database) : OutboxTest(database)
{
    [Test]
    public async Task Should_Send_And_Push_What_A_Filter_Hides()
    {
        var (sender, clients) = (new FakeSender(), new Clients());
        using var host = Build(sender, services: services => services.AddSingleton<IEventPusher<Launched>>(clients));

        // The savepoint has the commit read which of the events are still there.
        await using (var scope = host.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
            await using var transaction = await context.Database.BeginTransactionAsync(Cancellation);
            await transaction.CreateSavepointAsync("pad", Cancellation);
            context.Launches.Add(new() { Pad = "39A" });
            await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched("39A"), cancellationToken: Cancellation);
            await context.SaveChangesAsync(Cancellation);
            await transaction.CreateSavepointAsync("next", Cancellation);
            await transaction.RollbackToSavepointAsync("next", Cancellation);
            await transaction.CommitAsync(Cancellation);
        }

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["39A"]);
        await ( await host.WithContext(context => context.Launches.CountAsync(Cancellation)) ).Should().BeEqualTo(0);
        await ( await All<Launch>(host) ).Should().HaveSingleItem();
        await ( await All<OutboxMessage>(host) ).Should().HaveSingleItem();

        await host.StartAsync(Cancellation);
        await Wait.Until(async () => ( await All<OutboxMessage>(host) ).Count == 0, Cancellation);
        await sender.SentJson.Should().BeEquivalentTo(["""{"pad":"39A"}"""]);
        await host.StopAsync(Cancellation);

        // Another instance has it now, and gives it up when it is done.
        var before = ( await All<OutboxLease>(host) ).Single().Holder;
        using var next = Build(sender);
        await next.Services.GetServices<IOutboxSender>().Single().SendAllAsync(Cancellation);
        var lease = ( await All<OutboxLease>(next) ).Single();
        await ( lease.ExpiresAt < DateTime.UtcNow ).Should().BeTrue();
        await ( lease.Holder != before && lease.Holder != Guid.Empty ).Should().BeTrue();

        // One that asks while another has it finds the row that says so.
        var store = Store(next);
        await ( await store.TakeLeaseAsync(Guid.NewGuid(), TimeSpan.FromMinutes(1), Cancellation) ).Should().BeTrue();
        await ( await store.TakeLeaseAsync(Guid.NewGuid(), TimeSpan.FromMinutes(1), Cancellation) ).Should().BeFalse();
    }

    [Test]
    public async Task Should_List_Resend_And_Delete_Refused_Events_A_Filter_Hides()
    {
        using var host = Build(new FakeSender(_ => throw new EventRefusedException("too large")), options => options.SendInBackground = false);
        var (outbox, refused) = (host.Services.GetServices<IOutboxSender>().Single(), host.Services.GetRequiredService<IRefusedEvents>());
        await host.Launch("39A", Cancellation);

        await outbox.SendAllAsync(Cancellation);
        await ( await refused.ListAsync(cancellationToken: Cancellation) ).Should().HaveSingleItem();
        await ( await refused.ResendAllAsync(Cancellation) ).Should().BeEqualTo(1);
        await outbox.SendAllAsync(Cancellation);
        await ( await refused.ListAsync(cancellationToken: Cancellation) ).Should().HaveSingleItem();

        await host.WithContext(context => context.Database.ExecuteSqlAsync(Database.RefusedBefore(1, TimeSpan.FromDays(31)), Cancellation));
        await ( await Store(host).DeleteRefusedAsync(TimeSpan.FromDays(30), 100, Cancellation) ).Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Count_The_Failures_Of_An_Event_A_Filter_Hides()
    {
        using var host = Build(new FakeSender(_ => throw new TimeoutException("the broker is away")), options => options.SendInBackground = false);
        await host.Launch("39A", Cancellation);

        await host.Services.GetServices<IOutboxSender>().Single().SendAllAsync(Cancellation);

        await ( await All<OutboxMessage>(host) ).Single().Attempts.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Handle_An_Event_Once_And_Forget_It_In_The_End()
    {
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        using var host = Build(
            new FakeSender(),
            services: services => services.AddSingleton<TimeProvider>(time).AddInboxEvent<LaunchContext, Launched>("crew", nameof(Launched))
        );

        await Receive(host);
        await Receive(host);

        await ( await All<Launch>(host) ).Should().HaveSingleItem();
        await ( await All<InboxMessage>(host) ).Should().HaveSingleItem();
        time.Advance(new InboxOptions().Retention + TimeSpan.FromSeconds(1));
        await host.Services.GetServices<IInboxCleaner>().Single().CleanAsync(Cancellation);
        await ( await All<InboxMessage>(host) ).Should().BeEmpty();
    }

    private static async Task Receive(IHost host)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
        var outcome = await scope.ServiceProvider.GetServices<IEventInbox<Launched, Outcome>>()
                                 .Single()
                                 .HandleAsync(
                                      "1",
                                      "/Mission.Control",
                                      async token =>
                                      {
                                          context.Launches.Add(new() { Pad = "39A" });
                                          await context.SaveChangesAsync(token);
                                          return new Done();
                                      },
                                      Cancellation
                                  );
        await ( outcome.Value is Done ).Should().BeTrue();
    }

    private static Task<List<T>> All<T>(IHost host) where T : class => host.WithContext(context => context.Set<T>().IgnoreQueryFilters().AsNoTracking().ToListAsync(Cancellation));

    private new IHost Build(IEventSender sender, Action<OutboxOptions>? configure = null, Action<IServiceCollection>? services = null) =>
        base.Build(
            sender,
            configure,
            collection =>
            {
                collection.ConfigureDbContext<LaunchContext>(options => options.ReplaceService<IModelCustomizer, HidesEverything>());
                services?.Invoke(collection);
            }
        );

    private sealed class Clients : IEventPusher<Launched>
    {
        public ConcurrentQueue<string> Pushed { get; } = [];

        public ValueTask PushAsync(PublishedEvent<Launched> published, CancellationToken cancellationToken)
        {
            Pushed.Enqueue(published.Event.Pad);
            return ValueTask.CompletedTask;
        }
    }
}

/// <summary>What an application's OnModelCreating does, which has the tables of the outbox and the inbox there already.</summary>
internal sealed class HidesEverything(ModelCustomizerDependencies dependencies) : RelationalModelCustomizer(dependencies)
{
    public override void Customize(ModelBuilder modelBuilder, DbContext context)
    {
        base.Customize(modelBuilder, context);
        modelBuilder.AddLaunchPadEvents();
        foreach (var entity in modelBuilder.Model.GetEntityTypes()) entity.SetQueryFilter(Expression.Lambda(Expression.Constant(false), Expression.Parameter(entity.ClrType)));
    }
}
