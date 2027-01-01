using System.Data.Common;
using Events.EntityFramework.Tests.Sender;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Tests;

#pragma warning disable CA2025 // Every task that uses a host is awaited before the host is disposed

namespace Events.EntityFramework.Tests;

/// <summary>What is tried again after a failure, and by whom: Entity Framework Core until the handler begins, and only the broker after that.</summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class InboxRetryTests(TestDatabase database) : InboxTest(database)
{
    // It would find its services and the context as the failed attempt left them. The broker's next delivery has its own.
    [Test]
    public async Task Should_Not_Run_The_Handler_Again_With_A_Strategy_That_Retries()
    {
        using var host = Build(services => services.ConfigureDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, retries: true)));
        var runs = 0;

        Task<Outcome> receive() => Receive(
            host,
            "1",
            async (context, token) =>
            {
                await Launch("39A")(context, token);
                return ++runs == 1 ? throw new TimeoutException("Worth another try.") : new Done();
            }
        );

        await Assert.That(receive).Throws<TimeoutException>();
        await runs.Should().BeEqualTo(1);
        await ( await Handled(host) ).Should().BeEqualTo(0);
        await Receive(host, "1", Launch("40"));
        await Receive(host, "1", Launch("41"));
        await ( await Pads(host) ).Should().BeEquivalentTo(["40"]);
    }

    // Until the handler has begun it is safe, and needs no delivery of the broker's.
    [Test]
    public async Task Should_Retry_Until_The_Handler_Begins()
    {
        var begin = new FailingBegin();
        using var host = Build(services => services.ConfigureDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, retries: true).AddInterceptors(begin)));

        await Receive(host, "0", Launch("before"));
        begin.Begun = 0;

        await Receive(host, "1", Launch("39A"));

        await begin.Begun.Should().BeEqualTo(2);
        await ( await Pads(host) ).Should().BeEquivalentTo(["before", "39A"]);
        await ( await Handled(host) ).Should().BeEqualTo(2);
    }

    // Its savepoint is the last thing before the handler.
    [Test]
    public async Task Should_Retry_When_The_Connection_Is_Lost_At_The_Savepoint()
    {
        var savepoint = new FailingSavepoint();
        using var host = Build(services => services.ConfigureDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, retries: true).AddInterceptors(savepoint)));

        await Receive(host, "0", Launch("before"));
        savepoint.Created = 0;

        await Receive(host, "1", Launch("39A"));

        // The inbox's two, and the one Entity Framework Core makes for the handler's save.
        await savepoint.Created.Should().BeEqualTo(3);
        await ( await Pads(host) ).Should().BeEquivalentTo(["before", "39A"]);
        await ( await Handled(host) ).Should().BeEqualTo(2);
    }

    // The commit reached the database, and the connection was lost before anyone heard of it.
    [Test]
    public async Task Should_Know_A_Commit_That_Seemed_To_Fail()
    {
        using var host = Build(services => services.ConfigureDbContext<LaunchContext>(options => options.AddInterceptors(new LostCommit())));

        await Assert.That(() => Receive(host, "1", Launch("39A"))).Throws<TimeoutException>();
        await Receive(host, "1", Launch("40"));

        await ( await Pads(host) ).Should().BeEquivalentTo(["39A"]);
    }

    // While the second copy waits for the first one.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Say_That_The_Connection_Was_Lost_Before_The_Handler_Began(bool retries)
    {
        SkipSqlite("is a file, so there is no session to lose");
        using var host = Build(services => services.ConfigureDbContext<LaunchContext>(options => options.UseDatabase(Database.Kind, retries: retries)));
        var (running, finish) = (new TaskCompletionSource(), new TaskCompletionSource());

        var one = Receive(
            host,
            "1",
            async (context, token) =>
            {
                running.SetResult();
                await finish.Task;
                return new Retry();
            }
        );
        await running.Task;
        var two = Receive(host, "1", Launch("39A"));
        int? waiting = null;
        await Wait.Until(async () => ( waiting = await WaitingForALock() ) is { }, Cancellation);
        await Disconnect(waiting!.Value);
        finish.SetResult();
        await one;

        if (retries) await ( await two ).Value.Should().BeEqualTo(new Done());
        else await Assert.That(() => two).Throws<DbUpdateException>();
        await ( await Pads(host) ).Should().BeEquivalentTo(retries ? ["39A"] : Array.Empty<string>());
    }

    // Something around the inbox tries again: the context still tracks what was rolled back, so a handler can take it for saved.
    [Test]
    [Arguments("throw")]
    [Arguments("retry")]
    public async Task Should_Not_Run_Again_In_The_Scope_Of_A_Failure(string how)
    {
        using var host = Build();
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<LaunchContext>();
        var runs = 0;
        async Task<Outcome> receive() => await Inbox<Launched>(scope).HandleAsync(
            new Delivery("1", Source),
            async token =>
            {
                if (await context.Bookings.FindAsync([5], token) is null)
                {
                    context.Bookings.Add(new() { Id = 5 });
                    await context.SaveChangesAsync(token);
                }

                return ++runs > 1 ? new Done() : how == "retry" ? new Retry() : throw new TimeoutException();
            },
            Cancellation
        );

        if (how == "retry") await receive();
        else await Assert.That(receive).Throws<TimeoutException>();
        await Assert.That(receive).Throws<InvalidOperationException>().WithMessageContaining("in a scope of its own");

        await runs.Should().BeEqualTo(1);
        await ( await Handled(host) ).Should().BeEqualTo(0);
    }

    /// <summary>The first transaction can't begin, in a way that is worth another try.</summary>
    private sealed class FailingBegin : DbTransactionInterceptor
    {
        // The database is checked in a transaction too, before the first event.
        public int Begun { get; set; } = 1;

        public override ValueTask<InterceptionResult<DbTransaction>> TransactionStartingAsync(
            DbConnection connection,
            TransactionStartingEventData eventData,
            InterceptionResult<DbTransaction> result,
            CancellationToken cancellationToken = default
        ) => ++Begun == 1 ? throw new TimeoutException("The connection is gone.") : new(result);
    }

    private sealed class FailingSavepoint : DbTransactionInterceptor
    {
        // The check of the database makes some too, before the first event.
        public int Created { get; set; } = 1;

        public override ValueTask<InterceptionResult> CreatingSavepointAsync(
            DbTransaction transaction,
            TransactionEventData eventData,
            InterceptionResult result,
            CancellationToken cancellationToken = default
        ) => ++Created == 1 ? throw new TimeoutException("The connection is gone.") : new(result);
    }

    /// <summary>Commits the first transaction, and then the connection is lost.</summary>
    private sealed class LostCommit : DbTransactionInterceptor
    {
        private int _commits;

        public override async ValueTask<InterceptionResult> TransactionCommittingAsync(
            DbTransaction transaction,
            TransactionEventData eventData,
            InterceptionResult result,
            CancellationToken cancellationToken = default
        )
        {
            if (++_commits > 1) return result;
            await transaction.CommitAsync(cancellationToken);
            throw new TimeoutException("The connection is gone.");
        }
    }
}
