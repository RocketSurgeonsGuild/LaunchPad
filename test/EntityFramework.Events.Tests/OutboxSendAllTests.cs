using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Rocket.Surgery.LaunchPad.EntityFramework.Events;
using Rocket.Surgery.LaunchPad.Events;

namespace EntityFramework.Events.Tests;

/// <summary>
///     What runs now and then sends the outbox with the <see cref="IOutboxSender" /> the background service uses, beside it or in its place.
/// </summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class OutboxSendAllTests(TestDatabase database) : OutboxTest(database)
{
    // More than one batch, and one event that waits longer than the rest of the run would for a background service.
    [Test]
    public async Task Should_Send_All_That_Waits_And_Give_The_Lease_Up()
    {
        var sender = new FakeSender();
        using var host = Build(sender, NotInBackground);
        await host.StartAsync(Cancellation);
        for (var i = 0; i < 7; i++) await host.Launch($"{i}", Cancellation);
        await Task.Delay(200, Cancellation);
        await sender.Sent.IsEmpty.Should().BeTrue();

        await Outbox(host).SendAllAsync(Cancellation);

        await sender.SentJson.Should().BeEquivalentTo(Enumerable.Range(0, 7).Select(i => $$"""{"pad":"{{i}}"}"""));
        await ( await Waiting(host) ).Should().BeEqualTo(0);
        await ( await host.WithContext(context => context.Set<OutboxLease>().CountAsync(lease => lease.ExpiresAt > DateTime.UtcNow, Cancellation)) ).Should().BeEqualTo(0);
        await host.StopAsync(Cancellation);
    }

    [Test]
    public async Task Should_Leave_The_Events_To_The_Instance_That_Has_The_Lease()
    {
        var (background, timer) = (new FakeSender(), new FakeSender());
        using var application = Build(background);
        using var function = Build(timer, NotInBackground);
        await application.StartAsync(Cancellation);
        await application.Launch("39A", Cancellation);
        await HostExtensions.Until(() => !background.Sent.IsEmpty, Cancellation);

        await function.Launch("40", Cancellation);
        await Outbox(function).SendAllAsync(Cancellation);

        await HostExtensions.Until(() => background.Sent.Count == 2, Cancellation);
        await timer.Sent.IsEmpty.Should().BeTrue();

        // It takes over from an application that stopped, without waiting for the lease to end.
        await application.StopAsync(Cancellation);
        await function.Launch("41", Cancellation);
        await Outbox(function).SendAllAsync(Cancellation);
        await timer.SentJson.Should().BeEquivalentTo(["""{"pad":"41"}"""]);
    }

    // It ends although nothing could be sent, and says nothing of it but the log: the events are there for the next time.
    [Test]
    public async Task Should_End_While_The_Broker_Is_Away()
    {
        var away = true;
        var sender = new FakeSender(events => away ? throw new TimeoutException("The broker is away.") : new(events.Count));
        using var host = Build(sender, NotInBackground);
        for (var i = 0; i < 7; i++) await host.Launch($"{i}", Cancellation);

        await Outbox(host).SendAllAsync(Cancellation);
        await ( await Waiting(host) ).Should().BeEqualTo(7);

        away = false;
        await Task.Delay(150, Cancellation);
        await Outbox(host).SendAllAsync(Cancellation);
        await sender.Sent.Count.Should().BeEqualTo(7);
    }

    // Whoever runs it learns that nothing was sent; the background service logs it and goes on.
    [Test]
    public async Task Should_Fail_When_The_Database_Does()
    {
        using var host = Build(new FakeSender(), NotInBackground);
        await host.WithContext(context => context.Database.ExecuteSqlRawAsync("DROP TABLE \"LaunchPadOutboxLease\"", Cancellation));

        await Assert.That(() => Outbox(host).SendAllAsync(Cancellation)).Throws<Exception>();
    }

    // Both in one application: they take turns with one lease.
    [Test]
    public async Task Should_Send_Beside_The_Background_Service()
    {
        var sender = new FakeSender();
        using var host = Build(sender);
        await host.StartAsync(Cancellation);

        for (var i = 0; i < 50; i++)
        {
            await host.Launch($"{i}", Cancellation);
            await Outbox(host).SendAllAsync(Cancellation);
        }

        await HostExtensions.Until(async () => await Waiting(host) == 0, Cancellation);
        await host.StopAsync(Cancellation);
        await sender.Sent.Select(e => e.Id).Distinct().Count().Should().BeEqualTo(50);
        await sender.Sent.Count.Should().BeEqualTo(50);
    }

    // The settings are checked when the application starts, not when the timer first runs.
    [Test]
    public async Task Should_Not_Start_With_Wrong_Settings()
    {
        using var host = Build(new FakeSender { MaxSendDuration = TimeSpan.FromMinutes(1) }, NotInBackground);

        await Assert.That(() => host.StartAsync(Cancellation)).Throws<InvalidOperationException>().WithMessageContaining("LeaseDuration");
    }

    private static void NotInBackground(OutboxOptions options)
    {
        options.SendInBackground = false;
        options.BatchSize = 3;
    }

    private static IOutboxSender Outbox(IHost host) => host.Services.GetServices<IOutboxSender>().Single();
}
