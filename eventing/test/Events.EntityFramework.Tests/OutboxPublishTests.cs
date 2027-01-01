using System.Diagnostics;
using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

namespace Events.EntityFramework.Tests;

/// <summary>
///     Publishing an event adds it to the application's own changes, so it is saved with them or not at all.
/// </summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public partial class OutboxPublishTests(TestDatabase database) : OutboxTest(database)
{
    [Test]
    public async Task Should_Save_An_Event_With_The_Applications_Changes()
    {
        using var host = Build(new FakeSender());
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
        using var request = new Activity("request").SetIdFormat(ActivityIdFormat.W3C).Start();
        request.TraceStateString = "vendor=value";

        context.Launches.Add(new() { Pad = "39A" });
        await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched("39A"), cancellationToken: Cancellation);
        await ( await Waiting(host) ).Should().BeEqualTo(0);
        await context.SaveChangesAsync(Cancellation);

        var message = await host.WithContext(c => c.Set<OutboxMessage>().SingleAsync(Cancellation));
        await System.Text.Encoding.UTF8.GetString(message.Content).Should().BeEqualTo("""{"pad":"39A"}""");
        await message.EventHost.Should().BeEqualTo(Application.EventHost);
        await message.EventName.Should().BeEqualTo("Launched");
        await Guid.Parse(message.EventId).Version.Should().BeEqualTo(7);
        await ActivityContext.Parse(message.TraceParent!, null).TraceId.Should().BeEqualTo(request.TraceId);
        await message.TraceState.Should().BeEqualTo("vendor=value");
        await message.RefusedAt.Should().BeNull();
    }

    [Test]
    public async Task Should_Not_Save_An_Event_That_Is_Rolled_Back()
    {
        using var host = Build(new FakeSender());
        await using (var scope = host.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
            await using var transaction = await context.Database.BeginTransactionAsync(Cancellation);
            await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched("39A"), cancellationToken: Cancellation);
            await context.SaveChangesAsync(Cancellation);
            await transaction.RollbackAsync(Cancellation);
        }

        await ( await Waiting(host) ).Should().BeEqualTo(0);
        // The application decided that itself.
        await Logs.Of(LogLevel.Warning).Should().BeEmpty();
    }

    // Clearing the change tracker loses the event without a trace of it in the context.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Warn_About_An_Event_That_Is_Never_Saved(bool clear)
    {
        using var host = Build(new FakeSender());
        await using (var scope = host.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched("39A"), cancellationToken: Cancellation);
            if (clear) scope.ServiceProvider.GetRequiredService<LaunchContext>().ChangeTracker.Clear();
        }

        var warning = Logs.Of(LogLevel.Warning).Single();
        await warning.Should().StartWith("Launched (");
        await Guid.TryParse(warning["Launched (".Length..warning.IndexOf(')')], out _).Should().BeTrue();
        await ( await Waiting(host) ).Should().BeEqualTo(0);
    }

    // The application has the exception, and it did call SaveChangesAsync.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Not_Warn_About_An_Event_Whose_Save_Failed(bool clear)
    {
        using var host = Build(new FakeSender());
        await using (var scope = host.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
            context.Launches.Add(new() { Pad = null! });
            await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched("39A"), cancellationToken: Cancellation);
            await Assert.That(async () => await context.SaveChangesAsync(Cancellation)).Throws<DbUpdateException>();
            if (clear) context.ChangeTracker.Clear();
        }

        await Logs.Of(LogLevel.Warning).Should().BeEmpty();
        await ( await Waiting(host) ).Should().BeEqualTo(0);
    }

    // An interceptor that publishes what the entities have to say is part of the save.
    [Test]
    public async Task Should_Not_Warn_About_An_Event_That_Is_Published_By_A_Save_That_Fails()
    {
        using var host = Build(
            new FakeSender(),
            services: services => services.ConfigureDbContext<LaunchContext>((provider, options) => options.AddInterceptors(new PublishingInterceptor(provider)))
        );
        await using (var scope = host.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
            context.Launches.Add(new() { Pad = null! });
            await Assert.That(async () => await context.SaveChangesAsync(Cancellation)).Throws<DbUpdateException>();
        }

        await Logs.Of(LogLevel.Warning).Should().BeEmpty();
    }

    // What a context is made with can have a publisher itself, which then must not need the context. And nobody pays for the context of an event
    // that another one keeps.
    [Test]
    public async Task Should_Make_No_Context_But_The_One_That_Keeps_An_Event()
    {
        var made = new List<string>();
        using var host = Build(
            new FakeSender(),
            services: services => services.AddScoped<OwnPublisherInterceptor>()
                                          .ConfigureDbContext<LaunchContext>((provider, options) => options.AddInterceptors(provider.GetRequiredService<OwnPublisherInterceptor>()))
                                          .AddDbContext<OtherContext>(
                                               (_, options) =>
                                               {
                                                   made.Add(nameof(OtherContext));
                                                   options.UseDatabase(Database.Kind, ConnectionString);
                                               }
                                           )
                                          .AddOutboxEvents<OtherContext>(Application.Describe("Tests.OtherEvents", Application.Sends<Unknown>()), (_, _) => new FakeSender())
        );
        made.Clear();

        await using (var scope = host.Services.CreateAsyncScope())
        {
            var publisher = scope.ServiceProvider.GetRequiredService<IEventPublisher>();
            await publisher.PublishAsync(new Launched("39A"), cancellationToken: Cancellation);
            await scope.ServiceProvider.GetRequiredService<LaunchContext>().SaveChangesAsync(Cancellation);
        }

        await ( await Waiting(host) ).Should().BeEqualTo(1);
        await made.Should().BeEmpty();
    }

    // The outbox has the name of its context's type, so what the second one keeps would never be sent.
    [Test]
    public async Task Should_Refuse_Two_Contexts_Of_One_Name()
    {
        var services = new ServiceCollection();
        services.AddOutboxEvents<LaunchContext>(Application.Describe(Application.Sends<Launched>()), (_, _) => new FakeSender());

        await Assert.That(() => services.AddOutboxEvents<Other.LaunchContext>(Application.Describe("Tests.OtherEvents", Application.Sends<Launched>()), (_, _) => new FakeSender()))
                    .Throws<InvalidOperationException>()
                    .WithMessageContaining($"{typeof(Other.LaunchContext)} can't have an outbox");
    }

    // Nothing threw, so nothing but the warning says that the event is lost.
    [Test]
    public async Task Should_Warn_About_An_Event_Whose_Save_An_Interceptor_Suppressed()
    {
        using var host = Build(new FakeSender(), services: services => services.ConfigureDbContext<LaunchContext>(options => options.AddInterceptors(new SuppressingInterceptor())));
        await using (var scope = host.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
            await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched("39A"), cancellationToken: Cancellation);
            await context.SaveChangesAsync(Cancellation);
        }

        await Logs.Of(LogLevel.Warning).Single().Should().Contain("was published but never saved");
    }

    // No save was tried for the second event, and none for the first one either, once it had left the context.
    [Test]
    public async Task Should_Warn_About_An_Event_That_No_Save_Was_Tried_For()
    {
        using var host = Build(new FakeSender());
        await using (var scope = host.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
            var publisher = scope.ServiceProvider.GetRequiredService<IEventPublisher>();
            await publisher.PublishAsync(new Launched("39A"), cancellationToken: Cancellation);
            context.ChangeTracker.Clear();
            context.Launches.Add(new() { Pad = null! });
            await Assert.That(async () => await context.SaveChangesAsync(Cancellation)).Throws<DbUpdateException>();
            await publisher.PublishAsync(new Launched("40"), cancellationToken: Cancellation);
        }

        await Logs.Of(LogLevel.Warning).Count(warning => warning.Contains("was published but never saved", StringComparison.Ordinal)).Should().BeEqualTo(2);
    }

    [Test]
    public async Task Should_Not_Warn_About_An_Event_That_Was_Saved()
    {
        using var host = Build(new FakeSender());
        await using (var scope = host.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
            await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched("39A"), cancellationToken: Cancellation);
            await context.SaveChangesAsync(Cancellation);
            context.ChangeTracker.Clear();
        }

        await Logs.Of(LogLevel.Warning).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Say_What_To_Do_When_The_Context_Has_No_Outbox()
    {
        // A context the application makes itself, past the services that add the outbox to its model.
        using var host = Build(
            new FakeSender(),
            services: services => services.AddScoped(_ => new LaunchContext(new DbContextOptionsBuilder<LaunchContext>().UseDatabase(Database.Kind, ConnectionString).Options))
        );
        await using var scope = host.Services.CreateAsyncScope();

        var thrown = await Assert.That(async () => await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched("39A"), cancellationToken: Cancellation))
                                 .Throws<InvalidOperationException>();

        await thrown!.Message.Should().Contain("modelBuilder.AddLaunchPadEvents()");
    }

    // The outbox doesn't read ASP.NET Core's HTTP JSON options, where an application may have put its context.
    [Test]
    public async Task Should_Say_What_To_Do_When_No_Context_Declares_The_Event()
    {
        var sender = new FakeSender();
        using var host = Build(sender, services: services => services.AddOutboxEvents<LaunchContext>(Application.Describe(Application.Sends<Unknown>()), (_, _) => sender));
        await using var scope = host.Services.CreateAsyncScope();

        var thrown = await Assert.That(async () => await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Unknown(), cancellationToken: Cancellation))
                                 .Throws<NotSupportedException>();

        await thrown!.Message.Should().Contain("services.AddJsonTypeInfoResolver(...)");
    }

    // Each event would be kept, and sent, once for each registration.
    [Test]
    public async Task Should_Refuse_An_Event_Host_That_Was_Added_Already()
    {
        var services = new ServiceCollection();
        services.AddOutboxEvents<LaunchContext>(Application.Describe(Application.Sends<Launched>()), (_, _) => new FakeSender());

        await Assert.That(() => services.AddOutboxEvents<LaunchContext>(Application.Describe(Application.Sends<Launched>()), (_, _) => new FakeSender()))
                    .Throws<InvalidOperationException>()
                    .WithMessageContaining("was added already");
    }

    [Test]
    public async Task Should_Have_One_Outbox_For_The_Event_Hosts_Of_A_Context()
    {
        var sender = new FakeSender();
        using var host = Build(sender, services: services => services.AddOutboxEvents<LaunchContext>(Application.Describe("Tests.OtherEvents", Application.Sends<Launched>()), (_, _) => sender));

        await host.Services.GetServices<IOutboxSender>().Should().HaveSingleItem();
        await host.Launch("39A", Cancellation);
        await ( await Waiting(host) ).Should().BeEqualTo(2);
    }

    [Event]
    private sealed partial record Unknown;

    private sealed class OwnPublisherInterceptor(IEventPublisher publisher) : SaveChangesInterceptor
    {
        public IEventPublisher Publisher { get; } = publisher;
    }

    private sealed class OtherContext(DbContextOptions<OtherContext> options) : DbContext(options);

    private static class Other
    {
        public sealed class LaunchContext(DbContextOptions<LaunchContext> options) : DbContext(options);
    }

    private sealed class PublishingInterceptor(IServiceProvider services) : SaveChangesInterceptor
    {
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            await services.GetRequiredService<IEventPublisher>().PublishAsync(new Launched("39A"), cancellationToken: cancellationToken);
            return result;
        }
    }

    private sealed class SuppressingInterceptor : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default) =>
            new(InterceptionResult<int>.SuppressWithResult(0));
    }
}
