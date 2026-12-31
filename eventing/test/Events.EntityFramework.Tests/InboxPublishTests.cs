using Events.EntityFramework.Tests.Sender;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;
using Rocket.Surgery.LaunchPad.Events.EntityFramework;

#pragma warning disable CA2025 // Every task that uses a host is awaited before the host is disposed

namespace Events.EntityFramework.Tests;

/// <summary>What a handler publishes goes out once, after the commit of the inbox.</summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class InboxPublishTests(TestDatabase database) : InboxTest(database)
{
    // To the broker through the outbox, and to clients both of an event it keeps and of one only they get.
    [Test]
    public async Task Should_Publish_Once_And_After_The_Commit()
    {
        var clients = new Clients();
        using var host = Build(clients.Register);

        await Assert.That(() => Receive(host, "1", Publishing(host, new TimeoutException()))).Throws<TimeoutException>();
        await Pushes(host);
        await clients.Pushed.Should().BeEmpty();
        await ( await Waiting(host) ).Should().BeEqualTo(0);

        await Receive(host, "1", Publishing(host, null));
        await Receive(host, "1", Publishing(host, null));

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["launched, 1 handled", "counted, 1 handled"]);
        await ( await Waiting(host) ).Should().BeEqualTo(1);
        await Logs.Of(LogLevel.Warning).Should().BeEmpty();

        Func<LaunchContext, CancellationToken, IEventPublisher, Task<Outcome>> Publishing(IHost application, Exception? failure) =>
            async (context, token, publisher) =>
            {
                clients.State = async () => $"{await Handled(application)} handled";
                await publisher.PublishAsync(new Launched("39A"), cancellationToken: token);
                await publisher.PublishAsync(new Counted(), cancellationToken: token);
                await context.SaveChangesAsync(token);
                await Pushes(host);
                await clients.Pushed.Should().BeEmpty();
                return failure is { } ? throw failure : new Done();
            };
    }

    // An application that only receives has no outbox, and what it tells its own clients still waits.
    [Test]
    public async Task Should_Push_After_The_Commit_Without_An_Outbox()
    {
        var clients = new Clients();
        var builder = Host.CreateEmptyApplicationBuilder(new());
        // As EventsJoint does. The inbox needs no publisher of its own.
        builder.Services.AddLaunchPadEvents();
        builder.Services.AddDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, ConnectionString));
        Unchecked(builder.Services);
        builder.Services.AddInboxEvent<LaunchContext, Launched>(Control, nameof(Launched));
        clients.Register(builder.Services);
        using var host = builder.Build();
        clients.State = async () => $"{await Handled(host)} handled";

        await Receive(
            host,
            "1",
            async (_, token, publisher) =>
            {
                await publisher.PublishAsync(new Counted(), cancellationToken: token);
                await Pushes(host);
                await clients.Pushed.Should().BeEmpty();
                return new Done();
            }
        );

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["counted, 1 handled"]);
    }
}
