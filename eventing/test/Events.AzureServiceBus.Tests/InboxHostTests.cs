using System.Data.Common;
using Azure.Messaging.ServiceBus;
using Events.AzureServiceBus.Tests.Broker;
using Events.AzureServiceBus.Tests.Handlers;
using Keryx;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.AzureServiceBus.Tests;

/// <summary>
///     An application that handles each event once, wired by its joints alone: the event host registers the inbox, and the behavior LaunchPad
///     writes into a Keryx host uses it. <c>InboxTransactionTests</c> of <c>Events.EntityFramework.Tests</c> has every way a transaction can end.
/// </summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
[NotInParallel(nameof(Spans))]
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
        using var first = await Start(broker, NoSender, database);
        using var second = await Start(broker, NoSender, database);
        var finish = new TaskCompletionSource();
        Launching(first, finish.Task);
        Launching(second, finish.Task);

        await Send(broker, "copied");
        await Send(broker, "copied");
        // One handler runs, and the other's event waits for its row.
        await Wait.Until(() => first.Services.GetRequiredService<Handling>().All.Count + second.Services.GetRequiredService<Handling>().All.Count == 1, Cancellation);
        await Wait.Until(async () => await Query(first, context => server.WaitingForALock(context, Cancellation)) == 1, Cancellation);
        await broker.AllSettled.Should().BeEmpty();
        finish.SetResult();
        for (var i = 0; i < 2; i++) await ( await broker.Settlement() ).Outcome.Should().BeEqualTo("completed");
        await Task.WhenAll(first.StopAsync(Cancellation), second.StopAsync(Cancellation));

        await ( first.Services.GetRequiredService<Handling>().All.Count + second.Services.GetRequiredService<Handling>().All.Count ).Should().BeEqualTo(1);
        await ( await Launches(first) ).Should().BeEqualTo(1);

        // One that asks for its lease would wait for the same lock as the second event.
        static void NoSender(IServiceCollection services) => services.Configure<OutboxOptions>(options => options.SendInBackground = false);
    }

    // The database's session ends at the inbox's commit, before or after it is kept, and in both cases the application only hears that the
    // connection is gone. The broker may not be told that the event is handled, and the next delivery finds out.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Not_Complete_A_Message_When_Nobody_Knows_Whether_Its_Commit_Was_Kept(bool isKept)
    {
        Skip.When(server is Sqlite, "SQLite is a file, so there is no session to lose. InboxRetryTests has a commit whose answer is lost.");
        using var broker = new FakeServiceBus();
        var lost = new LostCommit(server, isKept);
        using var host = await Start(broker, services => services.ConfigureDbContext<LaunchContext>(options => options.AddInterceptors(lost)), server.NewDatabaseWithoutReconnecting);
        Launching(host);
        lost.Loses = context => host.Services.GetRequiredService<Holds>().Handlers.Contains(context);

        await Send(broker, "lost");

        await ( await broker.Settlement() ).Outcome.Should().BeEqualTo("abandoned");
        await ( await broker.Settlement() ).Outcome.Should().BeEqualTo("completed");
        await host.StopAsync(Cancellation);
        await lost.Lost.Should().BeEqualTo(1);
        await lost.WasStillThere.Should().BeFalse();
        await host.Services.GetRequiredService<Handling>().All.Count.Should().BeEqualTo(isKept ? 1 : 2);
        await ( await Launches(host) ).Should().BeEqualTo(1);
        await broker.AllSettled.Count.Should().BeEqualTo(2);
    }

    // A publisher that sends an event again, such as an outbox that died before it could delete the row, can give its message another ID. And
    // one that knows nothing of CloudEvents has only that. The attributes have one of two prefixes, whichever a client's library writes.
    [Test]
    [Arguments("cloudEvents_", "a", "cloudEvents_", "b")]
    [Arguments("cloudEvents:", "a", "cloudEvents:", "b")]
    [Arguments("cloudEvents:", "a", "cloudEvents_", "b")]
    [Arguments(null, "event", null, "event")]
    public async Task Should_Know_An_Event_Again(string? prefix, string messageId, string? nextPrefix, string nextMessageId)
    {
        using var broker = new FakeServiceBus();
        using var host = await Start(broker);
        Launching(host);

        foreach (var (attributes, message) in new[] { (prefix, messageId), (nextPrefix, nextMessageId) })
        {
            await Send(broker, message, properties: attributes is null ? new() { ["cloudEvents_type"] = "RocketLaunched" } : Attributes(attributes, "event"));
            await ( await broker.Settlement() ).Outcome.Should().BeEqualTo("completed");
        }

        await host.StopAsync(Cancellation);

        await host.Services.GetRequiredService<Handling>().All.Single().Message.Id.Should().BeEqualTo("event");
        await ( await Launches(host) ).Should().BeEqualTo(1);
        var row = await Query(host, context => context.Set<InboxMessage>().AsNoTracking().SingleAsync(Cancellation));
        await row.EventId.Should().BeEqualTo("event");
        await row.Source.Should().BeEqualTo(prefix is null ? null : "/Mission.Control");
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
        var log = new TestLogs();
        using var host = await Start(broker, services => services.AddSingleton(log.For<EventDeliveryHandler>()));
        var holds = host.Services.GetRequiredService<Holds>();
        host.Services.GetRequiredService<Handling>().Answer = async (handled, cancellationToken) =>
        {
            if (handled.Message.DeliveryCount > 1) return new Done();
            await Assert.That(() => holds.Handlers.Last().Database.ExecuteSqlRawAsync(server.Failure.Statement, cancellationToken)).Throws<DbException>();
            return new Done();
        };

        await Send(broker, "aborted");

        var settled = await broker.Settlement();
        await settled.Outcome.Should().BeEqualTo("abandoned");
        await settled.Reason.Should().BeEqualTo("System.InvalidOperationException");
        await log.Entries.Any(entry => entry.Exception?.Message.Contains(server.Failure.Reason, StringComparison.Ordinal) is true).Should().BeTrue();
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

    private static Dictionary<string, object> Attributes(string prefix, string id) =>
        new() { [$"{prefix}id"] = id, [$"{prefix}source"] = "/Mission.Control", [$"{prefix}type"] = "RocketLaunched" };

    private static async Task Send(FakeServiceBus broker, string messageId, string pad = "39A", Dictionary<string, object>? properties = null)
    {
        await using var client = new ServiceBusClient(broker.ConnectionString);
        await using var sender = client.CreateSender("RocketLaunched");
        var message = new ServiceBusMessage($$"""{"rocketId":"00000000-0000-0000-0000-000000000000","pad":"{{pad}}","window":"primary"}""") { MessageId = messageId };
        foreach (var (name, value) in properties ?? Attributes("cloudEvents_", messageId)) message.ApplicationProperties[name] = value;
        await sender.SendMessageAsync(message, Cancellation);
    }

    /// <summary>Ends the session of the first commit it is told to, which the database has kept by then or hasn't heard of.</summary>
    private sealed class LostCommit(DatabaseServer server, bool isKept) : DbTransactionInterceptor
    {
        public Func<DbContext, bool> Loses { get; set; } = _ => false;

        public int Lost { get; private set; }

        /// <summary>Whether the connection worked although its session was ended.</summary>
        public bool WasStillThere { get; private set; }

        public override async ValueTask<InterceptionResult> TransactionCommittingAsync(
            DbTransaction transaction,
            TransactionEventData eventData,
            InterceptionResult result,
            CancellationToken cancellationToken = default
        )
        {
            if (Lost > 0 || !Loses(eventData.Context!)) return result;
            Lost++;
            var connection = transaction.Connection!;
            if (isKept)
            {
                // Not through the driver's transaction, which would know then that it worked.
                await using var command = connection.CreateCommand();
                (command.CommandText, command.Transaction) = ("COMMIT", transaction);
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await server.Disconnect(connection);
            if (!isKept) return result;

            // The driver would only say that the transaction is over, and hand the lost connection to the next delivery. So it finds out here.
            await using var lost = connection.CreateCommand();
            lost.CommandText = "SELECT 1";
            await lost.ExecuteNonQueryAsync(cancellationToken);
            WasStillThere = true;
            throw new InvalidOperationException("The connection is still there.");
        }
    }
}
