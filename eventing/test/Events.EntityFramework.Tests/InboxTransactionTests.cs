using System.Data.Common;
using System.Transactions;
using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Rocket.Surgery.LaunchPad.Events;

#pragma warning disable CA2025 // Every task that uses a host is awaited before the host is disposed

namespace Events.EntityFramework.Tests;

/// <summary>The handler's changes are in the inbox's transaction, or the event doesn't count as handled: what a handler may do in it, and what is refused.</summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class InboxTransactionTests(TestDatabase database) : InboxTest(database)
{
    // PostgreSQL answers the commit with a rollback, and Npgsql says that it is committed. For SQL Server the statement alone failed.
    [Test]
    [Arguments("statement")]
    [Arguments("query")]
    public async Task Should_Not_Count_As_Handled_When_A_Failed_Statement_Was_Caught(string failure)
    {
        using var host = Build();

        Task<Outcome> receive() => Receive(
            host,
            "1",
            async (context, token) =>
            {
                await Launch("39A")(context, token);
                try
                {
                    if (failure == "statement") await context.Database.ExecuteSqlRawAsync(Database.FailingStatement, token);
                    else await context.Database.SqlQueryRaw<int>(Database.FailingQuery).ToListAsync(token);
                }
                catch (DbException) { }

                return new Done();
            }
        );

        if (Database.FailureEndsTransaction) await Assert.That(receive).Throws<InvalidOperationException>().WithMessageContaining(AbortedMessage);
        else await receive();
        await ( await Pads(host) ).Should().BeEquivalentTo(Database.FailureEndsTransaction ? Array.Empty<string>() : ["39A"]);
        await ( await Handled(host) ).Should().BeEqualTo(Database.FailureEndsTransaction ? 0 : 1);
    }

    // As MySQL does for a deadlock, without its driver's noticing. Npgsql doesn't notice this either, and what is committed then is without the
    // event's row and all that was saved before.
    [Test]
    public async Task Should_Not_Count_As_Handled_When_Another_Transaction_Took_The_Place_Of_The_Inboxs()
    {
        using var host = Build();

        await Assert.That(
                         () => Receive(
                             host,
                             "1",
                             async (context, token) =>
                             {
                                 await Launch("39A")(context, token);
                                 try
                                 {
                                     await context.Database.ExecuteSqlRawAsync("ROLLBACK; BEGIN TRANSACTION", token);
                                 }
                                 // The drivers that do notice.
                                 catch (Exception e) when (e is DbException or InvalidOperationException) { }

                                 return new Done();
                             }
                         )
                     )
                    .Throws<InvalidOperationException>()
                    .WithMessageContaining("ended the inbox's transaction");

        await ( await Pads(host) ).Should().BeEmpty();
        await ( await Handled(host) ).Should().BeEqualTo(0);
    }

    // Entity Framework Core makes a savepoint before a save, and the application can make its own.
    [Test]
    [Arguments("save")]
    [Arguments("savepoint")]
    public async Task Should_Handle_An_Event_Whose_Handler_Recovered_From_A_Failure(string how)
    {
        using var host = Build();
        await host.WithContext(context => { context.Bookings.Add(new() { Id = 7 }); return context.SaveChangesAsync(Cancellation); });

        await Receive(
            host,
            "1",
            async (context, token) =>
            {
                await Launch("39A")(context, token);
                if (how == "save")
                {
                    var taken = context.Bookings.Add(new() { Id = 7 });
                    await Assert.That(() => context.SaveChangesAsync(token)).Throws<DbUpdateException>();
                    taken.State = EntityState.Detached;
                }
                else
                {
                    await context.Database.CurrentTransaction!.CreateSavepointAsync("before", token);
                    await Assert.That(() => context.Database.ExecuteSqlRawAsync(Database.FailingStatement, token)).Throws<DbException>();
                    await context.Database.CurrentTransaction.RollbackToSavepointAsync("before", token);
                }

                return await Launch("41")(context, token);
            }
        );

        await ( await Pads(host) ).Should().BeEquivalentTo(["39A", "41"]);
        await ( await Handled(host) ).Should().BeEqualTo(1);
    }

    [Test]
    [Arguments("begin", "already in a transaction")]
    [Arguments("commit", "can't commit the inbox's transaction")]
    [Arguments("commit without waiting", "can't commit the inbox's transaction")]
    [Arguments("rollback", "can't roll back the inbox's transaction")]
    [Arguments("commit elsewhere", "can't commit the inbox's transaction")]
    [Arguments("dispose", "ended the inbox's transaction")]
    public async Task Should_Not_Let_The_Handler_End_The_Transaction(string how, string message)
    {
        using var host = Build();

        Task<Outcome> receive() => Receive(
            host,
            "1",
            async (context, token) =>
            {
                await Launch("39A")(context, token);
                switch (how)
                {
                    case "begin":
                        await context.Database.BeginTransactionAsync(token);
                        break;
                    case "commit":
                        await context.Database.CommitTransactionAsync(token);
                        break;
                    case "commit without waiting":
                        // ReSharper disable once MethodHasAsyncOverloadWithCancellation
                        context.Database.CommitTransaction();
                        break;
                    case "rollback":
                        // ReSharper disable once MethodHasAsyncOverloadWithCancellation
                        context.Database.RollbackTransaction();
                        break;
                    case "commit elsewhere":
                        await using (var other = await Share(host, context, token)) await other.Database.CommitTransactionAsync(token);
                        break;
                    default:
                        await context.Database.CurrentTransaction!.DisposeAsync();
                        break;
                }

                return new Done();
            }
        );

        await Assert.That(receive).Throws<InvalidOperationException>().WithMessageContaining(message);
        await ( await Pads(host) ).Should().BeEmpty();
        await ( await Handled(host) ).Should().BeEqualTo(0);
    }

    // Past what LaunchPad and Entity Framework Core see: the first leaves the inbox's transaction open without its context, and the second leaves
    // the context with a transaction that is over. No statement failed, so there is no exception to give as the reason, except with Npgsql, whose
    // transaction doesn't let go of its connection and refuses what is asked of it next.
    [Test]
    [Arguments("leave")]
    [Arguments("roll back with the driver")]
    public async Task Should_Not_Count_As_Handled_When_The_Transaction_Is_Not_The_Contexts_Any_More(string how)
    {
        using var host = Build();

        var thrown = await Assert.That(
                                      () => Receive(
                                          host,
                                          "1",
                                          async (context, token) =>
                                          {
                                              await Launch("39A")(context, token);
                                              if (how == "leave") await context.Database.UseTransactionAsync(null, token);
                                              else await context.Database.CurrentTransaction!.GetDbTransaction().RollbackAsync(token);
                                              return new Done();
                                          }
                                      )
                                  )
                                 .Throws<InvalidOperationException>()
                                 .WithMessageContaining("ended the inbox's transaction");

        await ( thrown!.InnerException is { } ).Should().BeEqualTo(how != "leave" && Database.Kind == DatabaseKind.PostgreSql);
        await ( await Pads(host) ).Should().BeEmpty();
        await ( await Handled(host) ).Should().BeEqualTo(0);
    }

    // Entity Framework Core forgets a transaction whose connection is gone, connects again, and commits the next save by itself. The next
    // delivery would do that work a second time.
    [Test]
    [Arguments("lost, save", "done")]
    [Arguments("lost, save", "retry")]
    [Arguments("lost, query", "done")]
    [Arguments("lost, query", "retry")]
    [Arguments("dispose", "done")]
    [Arguments("dispose, begin", "done")]
    [Arguments("dispose, statement", "done")]
    [Arguments("close", "retry")]
    public async Task Should_Not_Let_The_Handler_Save_Outside_The_Transaction(string how, string answer)
    {
        if (how.StartsWith("lost", StringComparison.Ordinal)) SkipSqlite("is a file, so there is no session to lose");
        // Npgsql notices by itself that the connection is gone, and SqlClient when it uses it.
        using var host = Build(services => services.ConfigureDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, Database.NoticesLostConnections(ConnectionString))));
        var refused = 0;

        Task<Outcome> receive() => Receive(
            host,
            "1",
            async (context, token, publisher) =>
            {
                await Launch("39A")(context, token);
                switch (how)
                {
                    case "lost, save":
                        await Disconnect(Database.SessionOf(context.Database.GetDbConnection()));
                        break;
                    case "lost, query":
                        await LoseConnection(context, token);
                        break;
                    case "close":
                        await context.Database.GetDbConnection().CloseAsync();
                        break;
                    case "dispose, statement":
                        // The application's own, which stays open.
                        await context.Database.OpenConnectionAsync(token);
                        goto default;
                    default:
                        await context.Database.CurrentTransaction!.DisposeAsync();
                        break;
                }

                // Whatever a handler goes on with, and however often.
                Func<Task>[] steps =
                [
                    () => context.Launches.CountAsync(token),
                    () => context.Database.ExecuteSqlRawAsync("INSERT INTO \"Launches\" (\"Pad\") VALUES ('statement')", token),
                    () => Launch("40")(context, token),
                    () => context.Launches.Where(launch => launch.Pad == "39A").ExecuteUpdateAsync(set => set.SetProperty(launch => launch.Pad, "updated"), token),
                    () => context.Database.BeginTransactionAsync(token),
                    () => Task.FromResult(context.Launches.Count()),
                    () => Task.FromResult(context.Database.BeginTransaction()),
                    async () =>
                    {
                        await publisher.PublishAsync(new Launched("39A"), cancellationToken: token);
                        await context.SaveChangesAsync(token);
                    },
                    () => Launch("41")(context, token),
                ];
                foreach (var step in steps)
                {
                    try
                    {
                        await step();
                    }
                    catch (Exception e) when (e is InvalidOperationException or DbException or DbUpdateException)
                    {
                        refused++;
                    }
                }

                context.ChangeTracker.Clear();
                return answer == "retry" ? new Retry() : new Done();
            }
        );

        if (answer == "retry") await ( await receive() ).Value.Should().BeEqualTo(new Retry());
        else await Assert.That(receive).Throws<InvalidOperationException>();
        await refused.Should().BeGreaterThanOrEqualTo(8);
        await ( await Pads(host) ).Should().BeEmpty();
        await ( await Handled(host) ).Should().BeEqualTo(0);
        await ( await Waiting(host) ).Should().BeEqualTo(0);

        await Receive(host, "1", Launch("again"));
        await ( await Pads(host) ).Should().BeEquivalentTo(["again"]);
    }

    // The guard is in every DbContext of the application, and only a handler's has an inbox around it.
    [Test]
    public async Task Should_Leave_The_Transactions_Of_The_Rest_Of_The_Application_Alone()
    {
        using var host = Build();

        await host.WithContext(
            context =>
            {
                foreach (var (pad, keep) in (ReadOnlySpan<(string, bool)>)[("39A", true), ("41", false)])
                {
                    using var transaction = context.Database.BeginTransaction();
                    context.Launches.Add(new() { Pad = pad });
                    context.SaveChanges();
                    if (keep) transaction.Commit();
                    else transaction.Rollback();
                }

                return Task.FromResult(context.Launches.Count());
            }
        );

        await ( await Pads(host) ).Should().BeEquivalentTo(["39A"]);
    }

    // It uses the inbox's connection and transaction, so it loses them too.
    [Test]
    public async Task Should_Not_Let_A_Second_Context_Save_Outside_The_Transaction()
    {
        SkipSqlite("is a file, so there is no session to lose");
        using var host = Build(services => services.ConfigureDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, Database.NoticesLostConnections(ConnectionString))));

        Task<Outcome> receive() => Receive(
            host,
            "1",
            async (context, token) =>
            {
                await using var other = await Share(host, context, token);
                await Launch("39A")(other, token);
                await LoseConnection(context, token);
                foreach (var pad in (string[])["40", "41"])
                {
                    await Assert.That(() => other.Launches.CountAsync(token)).Throws<InvalidOperationException>();
                    await Assert.That(() => Launch(pad)(other, token)).Throws<InvalidOperationException>();
                }

                return new Done();
            }
        );

        await Assert.That(receive).Throws<InvalidOperationException>();
        await ( await Pads(host) ).Should().BeEmpty();
        await ( await Handled(host) ).Should().BeEqualTo(0);
    }

    // It would be recorded as handled, and nothing would ever save them: not a behavior around the inbox either, if its save fails.
    [Test]
    [Arguments("change", true)]
    [Arguments("event", true)]
    [Arguments("cleared", false)]
    public async Task Should_Not_Count_As_Handled_With_Changes_Nobody_Saved(string what, bool refused)
    {
        using var host = Build();

        Task<Outcome> receive() => Receive(
            host,
            "1",
            async (context, token, publisher) =>
            {
                if (what == "event") await publisher.PublishAsync(new Launched("39A"), cancellationToken: token);
                else context.Launches.Add(new() { Pad = "39A" });
                if (what == "cleared") context.ChangeTracker.Clear();
                return new Done();
            }
        );

        if (refused) await Assert.That(receive).Throws<InvalidOperationException>().WithMessageContaining("changes in its DbContext that were not saved");
        else await receive();
        await ( await Handled(host) ).Should().BeEqualTo(refused ? 0 : 1);
    }

    // The handler would save its changes with another one, outside of the transaction.
    [Test]
    public async Task Should_Refuse_A_Context_That_Is_Not_The_Handlers()
    {
        using var host = Build(services => services.AddTransient(provider => ActivatorUtilities.CreateInstance<LaunchContext>(provider)));

        await Assert.That(() => host.StartAsync(Cancellation)).Throws<InvalidOperationException>().WithMessageContaining("registered as transient");
        await Assert.That(() => Receive(host, "1", Launch("39A"))).Throws<InvalidOperationException>().WithMessageContaining("registered as transient");
    }

    // The way for a handler that something else calls too.
    [Test]
    public async Task Should_Let_The_Handler_Use_The_Transaction_There_Is()
    {
        using var host = Build();

        await Receive(
            host,
            "1",
            async (context, token) =>
            {
                await using var own = context.Database.CurrentTransaction is null ? await context.Database.BeginTransactionAsync(token) : null;
                await Launch("39A")(context, token);
                if (own is { }) await own.CommitAsync(token);
                return new Done();
            }
        );

        await ( await Pads(host) ).Should().BeEquivalentTo(["39A"]);
        await ( await Handled(host) ).Should().BeEqualTo(1);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Refuse_A_Transaction_It_Did_Not_Begin(bool ambient)
    {
        if (ambient) SkipSqlite("has no support for System.Transactions");
        using var host = Build();
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
        using var around = ambient ? new TransactionScope(TransactionScopeAsyncFlowOption.Enabled) : null;
        await using var transaction = ambient ? null : await context.Database.BeginTransactionAsync(Cancellation);

        await Assert.That(async () => await Inbox<Launched>(scope).HandleAsync(new Delivery("1", Source), token => new(Launch("39A")(context, token)), Cancellation))
                    .Throws<InvalidOperationException>()
                    .WithMessageContaining("a transaction was begun before the inbox ran");
    }

    // The two ways a handler can have a second DbContext.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Cover_A_Second_Context_Only_On_The_Same_Connection(bool shares)
    {
        if (!shares) SkipSqlite("has one writer at a time, so a second connection fails in a handler, as SqliteTests has it");
        using var host = Build();

        await Receive(
            host,
            "1",
            async (context, token) =>
            {
                await using var other = shares ? await Share(host, context, token) : new LaunchContext(new DbContextOptionsBuilder<LaunchContext>().UseDatabase(Database.Kind, ConnectionString).Options);
                other.Launches.Add(new() { Pad = "39A" });
                await other.SaveChangesAsync(token);
                return new Retry();
            }
        );

        await ( await Pads(host) ).Should().BeEquivalentTo(shares ? [] : (string[])["39A"]);
    }

    private const string AbortedMessage = "a statement failed in the inbox's transaction";

    private static async Task<LaunchContext> Share(IHost host, LaunchContext context, CancellationToken cancellationToken)
    {
        var other = ActivatorUtilities.CreateInstance<LaunchContext>(host.Services.CreateScope().ServiceProvider);
        other.Database.SetDbConnection(context.Database.GetDbConnection());
        await other.Database.UseTransactionAsync(context.Database.CurrentTransaction!.GetDbTransaction(), cancellationToken);
        return other;
    }
}
