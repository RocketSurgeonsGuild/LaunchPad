using System.Data.Common;

using Events.EntityFramework.Tests.Sender;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Events;

namespace Events.EntityFramework.Tests;

/// <summary>What the outbox's table says about itself, whatever the database.</summary>
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[ClassDataSource<SqlServer>(Shared = SharedType.PerTestSession)]
[ClassDataSource<Sqlite>(Shared = SharedType.PerTestSession)]
public class OutboxBacklogTests(TestDatabase database) : OutboxTest(database)
{
    [Test]
    public async Task Should_Count_What_Waits_And_What_Was_Refused()
    {
        using var host = Build(new FakeSender());
        await ( await Store(host).MeasureAsync(100, Cancellation) ).Should().BeEqualTo(new OutboxBacklog(0, null, 0));

        await host.WithContext(context => context.Database.ExecuteSqlAsync(Database.RefusedBefore(3, TimeSpan.FromHours(1)), Cancellation));
        for (var pad = 1; pad <= 5; pad++) await host.Launch($"{pad}", Cancellation);
        var first = await host.WithContext(
            context => context.Set<OutboxMessage>().Where(message => message.RefusedAt == null).OrderBy(message => message.Sequence).Select(message => message.Time).FirstAsync(Cancellation)
        );

        await ( await Store(host).MeasureAsync(100, Cancellation) ).Should().BeEqualTo(new OutboxBacklog(5, first, 3));
        // No further than it is told to.
        await ( await Store(host).MeasureAsync(2, Cancellation) ).Should().BeEqualTo(new OutboxBacklog(2, first, 2));
    }

    // A long outbox is what it is there for, so it may not read all of it.
    [Test]
    public async Task Should_Not_Read_More_Than_It_Counts()
    {
        var commands = new Commands();
        using var host = Build(new FakeSender(), services: services => services.ConfigureDbContext<LaunchContext>(options => options.AddInterceptors(commands)));
        await host.Launch("39A", Cancellation);
        commands.Texts.Clear();

        await Store(host).MeasureAsync(100, Cancellation);

        string[] counts = [.. commands.Texts.Where(text => text.Contains("COUNT(", StringComparison.OrdinalIgnoreCase))];
        await counts.Length.Should().BeEqualTo(2);
        await counts.All(text => text.Contains("LIMIT", StringComparison.Ordinal) || text.Contains("TOP(", StringComparison.Ordinal)).Should().BeTrue();
    }

    private sealed class Commands : DbCommandInterceptor
    {
        public System.Collections.Concurrent.ConcurrentQueue<string> Texts { get; } = [];

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Texts.Enqueue(command.CommandText);
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
