using Events.EntityFramework.Tests.Sender;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;
using Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;
using Rocket.Surgery.LaunchPad.Tests;

#pragma warning disable CA2025 // Every task that uses a host is awaited before the host is disposed

namespace Events.EntityFramework.Tests;

/// <summary>What one writer at a time makes different. Everything else runs on all of the databases.</summary>
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class SqliteTests(TestDatabase database) : OutboxTest(database)
{
    [Test]
    public async Task Should_Send_Nothing_Of_A_Transaction_That_Is_Open()
    {
        var sender = new FakeSender();
        using var host = Build(sender);
        await host.StartAsync(Cancellation);
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
        // Without the lease it would wait to write that, and look for nothing.
        await Wait.Until(() => context.Set<OutboxLease>().AnyAsync(lease => lease.Holder != Guid.Empty, Cancellation), Cancellation);
        await using (var undone = await context.Database.BeginTransactionAsync(Cancellation)) await Publish("undone");
        context.ChangeTracker.Clear();
        await using var transaction = await context.Database.BeginTransactionAsync(Cancellation);
        await Publish("39A");

        // The sender has looked again, or waits to write.
        var (writers, answered) = (( (Sqlite)Database ).Writers, ( (Sqlite)Database ).Writers.Answered(ConnectionString));
        await Wait.Until(() => writers.Waiting(ConnectionString) > 0 || writers.Answered(ConnectionString) >= answered + 2, Cancellation);
        await sender.Sent.Should().BeEmpty();
        await transaction.CommitAsync(Cancellation);

        await Wait.Until(async () => await Waiting(host) == 0, Cancellation);
        await host.StopAsync(Cancellation);
        await sender.SentJson.Should().BeEquivalentTo(["""{"pad":"39A"}"""]);

        async Task Publish(string pad)
        {
            await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched(pad), cancellationToken: Cancellation);
            await context.SaveChangesAsync(Cancellation);
        }
    }

    // The sender knows a row it has sent by its number, and may delete it later. Without AUTOINCREMENT the next event would get the same.
    [Test]
    public async Task Should_Not_Give_The_Number_Of_A_Sent_Event_To_The_Next()
    {
        var sender = new FakeSender();
        using var host = Build(sender);
        await host.Launch("39A", Cancellation);
        var sent = await Number(host);
        await host.StartAsync(Cancellation);
        await Wait.Until(async () => await Waiting(host) == 0, Cancellation);
        await host.StopAsync(Cancellation);

        await host.Launch("40", Cancellation);

        await ( await Number(host) ).Should().BeGreaterThan(sent);

        static Task<long> Number(IHost host) => host.WithContext(context => context.Set<OutboxMessage>().Select(message => message.Sequence).SingleAsync(Cancellation));
    }

    // The inbox's transaction is the one writer, so the second context waits for the handler that waits for it.
    [Test]
    public async Task Should_Fail_The_Event_Of_A_Handler_That_Saves_Through_A_Second_Connection()
    {
        ConnectionString = new SqliteConnectionStringBuilder(ConnectionString) { DefaultTimeout = 1 }.ConnectionString;
        using var host = Build();

        var thrown = await Assert.That(
                         () => Receive(
                             host,
                             "1",
                             async (context, token) =>
                             {
                                 await Launch(context, "39A", token);
                                 await using var other = new LaunchContext(new DbContextOptionsBuilder<LaunchContext>().UseDatabase(DatabaseKind.Sqlite, ConnectionString).Options);
                                 await Launch(other, "40", token);
                                 return new Done();
                             }
                         )
                     )
                    .Throws<DbUpdateException>();

        await thrown!.InnerException!.Message.Should().Contain("database is locked");
        await ( await host.WithContext(context => context.Launches.CountAsync(Cancellation)) ).Should().BeEqualTo(0);
        await ( await host.WithContext(context => context.Set<InboxMessage>().CountAsync(Cancellation)) ).Should().BeEqualTo(0);
    }

    // SQLite ends a transaction only for a statement that asks for it, and what comes after it would be committed by itself.
    [Test]
    public async Task Should_Not_Count_As_Handled_When_A_Statement_Rolled_The_Transaction_Back()
    {
        using var host = Build();

        await Assert.That(
                         () => Receive(
                             host,
                             "1",
                             async (context, token) =>
                             {
                                 await Launch(context, "39A", token);
                                 await Assert.That(() => context.Database.ExecuteSqlRawAsync("INSERT OR ROLLBACK INTO \"LaunchPadInbox\" SELECT * FROM \"LaunchPadInbox\"", token)).Throws<SqliteException>();
                                 context.ChangeTracker.Clear();
                                 await Assert.That(() => Launch(context, "40", token)).Throws<InvalidOperationException>();
                                 context.ChangeTracker.Clear();
                                 return new Done();
                             }
                         )
                     )
                    .Throws<InvalidOperationException>()
                    .WithMessageContaining("ended the inbox's transaction");

        await ( await host.WithContext(context => context.Launches.CountAsync(Cancellation)) ).Should().BeEqualTo(0);
        await ( await host.WithContext(context => context.Set<InboxMessage>().CountAsync(Cancellation)) ).Should().BeEqualTo(0);
    }

    // Only writers wait: a repeat is skipped, and a clean inbox left alone, while a handler runs for as long as it likes.
    [Test]
    public async Task Should_Not_Wait_For_A_Handler_To_Read()
    {
        using var host = Build();
        await Receive(host, "1", (_, _) => Task.FromResult<Outcome>(new Done()));
        var (running, finish) = (new TaskCompletionSource(), new TaskCompletionSource());
        var handling = Receive(
            host,
            "2",
            async (_, _) =>
            {
                running.SetResult();
                await finish.Task;
                return new Done();
            }
        );
        await running.Task;

        // One that waited would fail in the end, as the handler goes on only after both.
        await Receive(host, "1", (_, _) => throw new InvalidOperationException("It was handled."));
        await Cleaner(host).CleanAsync(Cancellation);
        await Logs.Of(LogLevel.Warning).Concat(Logs.Of(LogLevel.Error)).Should().BeEmpty();

        finish.SetResult();
        await handling;
    }

    [Test]
    public async Task Should_Delete_Old_Events_After_The_Handler_That_Runs()
    {
        using var host = Build();
        await host.WithContext(context => context.Database.ExecuteSqlAsync(Database.HandledBefore(1500, TimeSpan.FromDays(8), "old"), Cancellation));
        var (running, finish) = (new TaskCompletionSource(), new TaskCompletionSource());
        var handling = Receive(
            host,
            "1",
            async (_, _) =>
            {
                running.SetResult();
                await finish.Task;
                return new Done();
            }
        );
        await running.Task;

        var cleaning = Task.Run(() => Cleaner(host).CleanAsync(Cancellation));
        await Wait.Until(async () => await Database.WaitingForALock(ConnectionString, Cancellation) is { }, Cancellation);
        await cleaning.IsCompleted.Should().BeFalse();
        finish.SetResult();
        await handling;
        await cleaning;

        await ( await host.WithContext(context => context.Set<InboxMessage>().CountAsync(Cancellation)) ).Should().BeEqualTo(1);
    }

    private IHost Build() => Build(new FakeSender(), services: services => services.AddInboxEvent<LaunchContext, Launched>("crew", nameof(Launched)));

    private static IInboxCleaner Cleaner(IHost host) => host.Services.GetServices<IInboxCleaner>().Single();

    private static Task Launch(LaunchContext context, string pad, CancellationToken cancellationToken)
    {
        context.Launches.Add(new() { Pad = pad });
        return context.SaveChangesAsync(cancellationToken);
    }

    private static async Task<Outcome> Receive(IHost host, string id, Func<LaunchContext, CancellationToken, Task<Outcome>> handler)
    {
        await Task.Yield();
        await using var scope = host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetServices<IEventInbox<Launched>>()
                          .Single()
                          .HandleAsync(new Delivery(id, "/"), token => new(handler(scope.ServiceProvider.GetRequiredService<LaunchContext>(), token)), Cancellation);
    }
}
