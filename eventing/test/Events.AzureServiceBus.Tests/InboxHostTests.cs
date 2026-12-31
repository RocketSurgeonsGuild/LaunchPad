using System.Diagnostics;
using Azure.Messaging.ServiceBus;
using Events.AzureServiceBus.Tests.Broker;
using Events.AzureServiceBus.Tests.Handlers;
using Keryx;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;

namespace Events.AzureServiceBus.Tests;

/// <summary>
///     An application that handles each event once, wired by its joints alone: the event host registers the inbox, and the behavior LaunchPad
///     writes into a Keryx host uses it. <c>InboxTests</c> of <c>Events.EntityFramework.Tests</c> has every way a transaction can end.
/// </summary>
[NeedsDocker]
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
[NotInParallel]
public class InboxHostTests(DatabaseServer server)
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Skip_A_Repeat_And_Say_So_In_The_Trace()
    {
        using var spans = new Spans();
        using var broker = new FakeServiceBus();
        using var host = await Start(broker);
        Launching(host);

        for (var i = 0; i < 2; i++)
        {
            await Send(broker, "repeated");
            await ( await broker.Settlement() ).Outcome.Should().BeEqualTo("completed");
        }

        await host.StopAsync(Cancellation);

        await host.Services.GetRequiredService<Handling>().All.Count.Should().BeEqualTo(1);
        await ( await Launches(host) ).Should().BeEqualTo(1);
        await spans.All.Where(span => span.OperationName == "process RocketLaunched" && span.GetTagItem("messaging.message.id") is "repeated")
                   .Select(span => $"{span.GetTagItem("launchpad.event.outcome")} {span.GetTagItem("launchpad.event.repeated") ?? "first"} {span.Status}")
                   .Should()
                   .BeEquivalentTo(["done first Unset", "done True Unset"]);
    }

    // Two applications that share a subscription and a database, as two instances of one do. Each handles one event at a time, so each has a copy.
    [Test]
    public async Task Should_Handle_Two_Copies_That_Two_Instances_Get_At_Once_Once()
    {
        using var broker = new FakeServiceBus();
        var database = server.NewDatabase;
        using var first = await Start(broker, database: database);
        using var second = await Start(broker, database: database);
        var finish = new TaskCompletionSource();
        Launching(first, finish.Task);
        Launching(second, finish.Task);

        await Send(broker, "copied");
        await Send(broker, "copied");
        await Until(async () => await Query(first, context => context.Database.SqlQueryRaw<int>(server.WaitingForALock).SingleAsync(Cancellation)) == 1);
        await broker.AllSettled.Should().BeEmpty();
        finish.SetResult();
        for (var i = 0; i < 2; i++) await ( await broker.Settlement() ).Outcome.Should().BeEqualTo("completed");
        await Task.WhenAll(first.StopAsync(Cancellation), second.StopAsync(Cancellation));

        await ( first.Services.GetRequiredService<Handling>().All.Count + second.Services.GetRequiredService<Handling>().All.Count ).Should().BeEqualTo(1);
        await ( await Launches(first) ).Should().BeEqualTo(1);
    }

    [Test]
    [Arguments("throw")]
    [Arguments("retry")]
    [Arguments("reject")]
    public async Task Should_Handle_An_Event_Again_That_Was_Not_Handled(string how)
    {
        using var broker = new FakeServiceBus();
        using var host = await Start(broker);
        var attempts = 0;
        Launching(host, answer: () => ++attempts > 1 ? new Done() : how switch { "throw" => throw new TimeoutException("Later."), "retry" => new Retry(), _ => new Reject("No such pad") });

        await Send(broker, "tried");
        await ( await broker.Settlement() ).Outcome.Should().BeEqualTo(how == "reject" ? "dead-lettered" : "abandoned");
        // Someone corrected what it was rejected for, and sent it again from the dead-letter queue.
        if (how == "reject") await Send(broker, "tried");
        await ( await broker.Settlement() ).Outcome.Should().BeEqualTo("completed");
        await host.StopAsync(Cancellation);

        await attempts.Should().BeEqualTo(2);
        await ( await Launches(host) ).Should().BeEqualTo(1);
    }

    // It is delivered until the broker gives up, and says why each time.
    [Test]
    public async Task Should_Say_Why_An_Event_Fails_Whose_Handler_Caught_A_Failed_Statement()
    {
        using var broker = new FakeServiceBus();
        using var host = await Start(broker);
        var holds = host.Services.GetRequiredService<Holds>();
        host.Services.GetRequiredService<Handling>().Answer = async (handled, cancellationToken) =>
        {
            if (handled.Message.DeliveryCount > 1) return new Done();
            await Assert.That(() => holds.Handlers.Last().Database.ExecuteSqlRawAsync(server.Failure.Statement, cancellationToken)).ThrowsException();
            return new Done();
        };

        await Send(broker, "aborted");

        var settled = await broker.Settlement();
        await settled.Outcome.Should().BeEqualTo("abandoned");
        await settled.Reason!.Should().Contain(server.Failure.Reason);
        await ( await broker.Settlement() ).Outcome.Should().BeEqualTo("completed");
        await host.StopAsync(Cancellation);
    }

    [Test]
    public async Task Should_Not_Record_An_Event_That_Is_Not_Valid()
    {
        using var broker = new FakeServiceBus();
        using var host = await Start(broker);

        await Send(broker, "invalid", pad: "");
        await ( await broker.Settlement() ).Reason.Should().BeEqualTo(RejectReasons.Invalid);
        await host.StopAsync(Cancellation);

        await ( await Query(host, context => context.Set<InboxMessage>().CountAsync(Cancellation)) ).Should().BeEqualTo(0);
    }

    // The same request can be that of two event hosts, one of them in a library, each with a subscription of its own.
    [Test]
    public async Task Should_Handle_An_Event_Once_For_Each_Subscription_That_Has_An_Inbox()
    {
        using var broker = new FakeServiceBus();
        using var host = await Start(broker, services => services.AddInboxEvent<LaunchContext, OnCountdownHeld.Message>("audit", "countdown.held"));

        foreach (var subscription in (string?[])["launch-control", "audit", "without-inbox", null])
        {
            for (var i = 0; i < 2; i++)
            {
                await using var scope = host.Services.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<ISender>().Send(new OnCountdownHeld.Message(new("weather")) { Id = "1", Subscription = subscription }, Cancellation);
            }
        }

        await host.StopAsync(Cancellation);
        await host.Services.GetRequiredService<Handling>().All.Select(handled => handled.Message.Subscription ?? "none")
                  .Should().BeEquivalentTo(["launch-control", "audit", "without-inbox", "without-inbox", "none", "none"]);
    }

    /// <summary>Has the handler of a launch save it, wait, and answer.</summary>
    private static void Launching(IHost host, Task? wait = null, Func<Outcome>? answer = null)
    {
        var holds = host.Services.GetRequiredService<Holds>();
        host.Services.GetRequiredService<Handling>().Answer = async (_, cancellationToken) =>
        {
            var context = holds.Handlers.Last();
            context.Launches.Add(new() { Id = Guid.NewGuid(), Pad = "39A" });
            await context.SaveChangesAsync(cancellationToken);
            if (wait is { }) await wait;
            return answer?.Invoke() ?? new Done();
        };
    }

    private Task<IHost> Start(FakeServiceBus broker, Action<IServiceCollection>? services = null, string? database = null) =>
        Application.Start(
            server,
            broker.ConnectionString,
            broker.AdministrationConnectionString,
            options => (options.MaxConcurrentEvents, options.RetryDelay) = (1, TimeSpan.Zero),
            services,
            database
        );

    private static Task<int> Launches(IHost host) => Query(host, context => context.Launches.CountAsync(Cancellation));

    private static async Task<T> Query<T>(IHost host, Func<LaunchContext, Task<T>> query)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<LaunchContext>());
    }

    private static async Task Until(Func<Task<bool>> condition)
    {
        var clock = Stopwatch.StartNew();
        while (!await condition())
        {
            if (clock.Elapsed > TimeSpan.FromSeconds(30)) throw new TimeoutException("It did not happen in 30 seconds.");
            await Task.Delay(20, Cancellation);
        }
    }

    private static async Task Send(FakeServiceBus broker, string id, string pad = "39A")
    {
        await using var client = new ServiceBusClient(broker.ConnectionString);
        await using var sender = client.CreateSender("RocketLaunched");
        await sender.SendMessageAsync(
            new($$"""{"rocketId":"00000000-0000-0000-0000-000000000000","pad":"{{pad}}","window":"primary"}""")
            {
                MessageId = id,
                ApplicationProperties = { ["cloudEvents_id"] = id, ["cloudEvents_source"] = "/Mission.Control", ["cloudEvents_type"] = "RocketLaunched" },
            },
            Cancellation
        );
    }
}
