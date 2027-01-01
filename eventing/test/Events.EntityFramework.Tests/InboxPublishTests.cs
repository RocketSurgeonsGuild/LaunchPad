using Events.EntityFramework.Tests.Sender;
using Microsoft.Extensions.Logging;
using Rocket.Surgery.LaunchPad.Events;

namespace Events.EntityFramework.Tests;

/// <summary>What a handler publishes is kept in the outbox once, in the inbox's transaction.</summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class InboxPublishTests(TestDatabase database) : InboxTest(database)
{
    [Test]
    public async Task Should_Publish_Once_And_With_The_Commit()
    {
        using var host = Build();

        await Assert.That(() => Receive(host, "1", Publishing(new TimeoutException()))).Throws<TimeoutException>();
        await ( await Waiting(host) ).Should().BeEqualTo(0);

        await Receive(host, "1", Publishing(null));
        await Receive(host, "1", Publishing(null));

        await ( await Waiting(host) ).Should().BeEqualTo(1);
        await Logs.Of(LogLevel.Warning).Should().BeEmpty();

        static Func<LaunchContext, CancellationToken, IEventPublisher, Task<Outcome>> Publishing(Exception? failure) =>
            async (context, token, publisher) =>
            {
                await publisher.PublishAsync(new Launched("39A"), cancellationToken: token);
                await context.SaveChangesAsync(token);
                return failure is { } ? throw failure : new Done();
            };
    }
}
