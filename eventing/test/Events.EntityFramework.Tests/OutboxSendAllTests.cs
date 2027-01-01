using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

namespace Events.EntityFramework.Tests;

/// <summary>
///     What runs now and then sends the outbox with the <see cref="IOutboxSender" /> the background service uses, beside it or in its place.
/// </summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class OutboxSendAllTests(TestDatabase database) : OutboxTest(database)
{
    // More than one batch.
    [Test]
    public async Task Should_Send_All_That_Waits_And_Give_The_Lease_Up()
    {
        var sender = new FakeSender();
        using var host = Build(sender, NotInBackground);
        await host.StartAsync(Cancellation);
        for (var i = 0; i < 7; i++) await host.Launch($"{i}", Cancellation);
        await host.Services.GetServices<IHostedService>().OfType<OutboxBackgroundService>().Single().ExecuteTask.Should().BeNull();
        await sender.Sent.IsEmpty.Should().BeTrue();

        await Outbox(host).SendAllAsync(Cancellation);

        await sender.SentJson.Should().BeEquivalentTo(Enumerable.Range(0, 7).Select(i => $$"""{"pad":"{{i}}"}"""));
        await ( await Waiting(host) ).Should().BeEqualTo(0);
        await ( await host.WithContext(context => context.Set<OutboxLease>().CountAsync(lease => lease.ExpiresAt > DateTime.UtcNow, Cancellation)) ).Should().BeEqualTo(0);
        await host.StopAsync(Cancellation);
    }

    // Whoever runs it learns that nothing was sent; the background service logs it and goes on.
    [Test]
    public async Task Should_Fail_When_The_Database_Does()
    {
        using var host = Build(new FakeSender(), NotInBackground);
        await host.WithContext(context => context.Database.ExecuteSqlRawAsync("DROP TABLE \"LaunchPadOutboxLease\"", Cancellation));

        await Assert.That(() => Outbox(host).SendAllAsync(Cancellation)).Throws<DbException>();
    }

    private static void NotInBackground(OutboxOptions options)
    {
        options.SendInBackground = false;
        options.BatchSize = 3;
    }

    private static IOutboxSender Outbox(IHost host) => host.Services.GetServices<IOutboxSender>().Single();
}
