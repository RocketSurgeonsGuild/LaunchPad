using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.Consumers.Tests;

/// <summary>
///     An inbox has a background service of its own, so an application that only receives events runs nothing that is about sending them.
/// </summary>
public class InboxBackgroundServiceTests
{
    // So that a service that does nothing fails its test and doesn't hold it up.
    private static readonly TimeSpan _limit = TimeSpan.FromSeconds(30);

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Only_Clean_In_An_Application_With_An_Inbox()
    {
        var inbox = new Inbox();
        using var host = Build(services => services.TryAddInbox("launches", _ => inbox));

        await host.Services.GetServices<IHostedService>().Select(service => service.GetType()).Should().BeEquivalentTo([typeof(InboxMonitorService), typeof(InboxBackgroundService)]);
        await host.StartAsync(Cancellation);
        await inbox.Cleaned.Task.WaitAsync(_limit, Cancellation);
        await host.StopAsync(Cancellation);

        await inbox.Verified.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Not_Start_With_An_Inbox_That_Can_Not_Be_Used()
    {
        using var host = Build(services => services.TryAddInbox("launches", _ => new Inbox { Unusable = true }));

        await Assert.That(() => host.StartAsync(Cancellation)).Throws<NotSupportedException>().WithMessage("not this database");
    }

    [Test]
    public async Task Should_Clean_Again_When_The_Interval_Is_Over_By_The_Applications_Clock()
    {
        var (inbox, time) = (new Inbox(), new WaitedClock(DateTimeOffset.UtcNow));
        var interval = TimeSpan.FromHours(3);
        using var host = Build(services => services.AddSingleton<TimeProvider>(time).Configure<InboxOptions>(options => options.CleaningInterval = interval).TryAddInbox("launches", _ => inbox));
        await host.StartAsync(Cancellation);

        // It begins to wait a moment after it cleaned.
        await Wait.Until(() => time.Waits(interval) == 1, Cancellation);
        await inbox.Runs.Should().BeEqualTo(1);
        time.Advance(interval);
        await Wait.Until(() => inbox.Runs == 2, Cancellation);

        await host.StopAsync(Cancellation);
    }

    private static IHost Build(Action<IServiceCollection> configure)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        configure(builder.Services);
        return builder.Build();
    }

    private sealed class Inbox : IInboxStore
    {
        private int _runs;

        public bool Unusable { get; init; }

        public int Verified { get; private set; }

        public TaskCompletionSource Cleaned { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task VerifyAsync(CancellationToken cancellationToken)
        {
            Verified++;
            return Unusable ? Task.FromException(new NotSupportedException("not this database")) : Task.CompletedTask;
        }

        public int Runs => _runs;

        public Task<int> DeleteAsync(TimeSpan retention, int count, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _runs);
            Cleaned.TrySetResult();
            return Task.FromResult(0);
        }

        public Task<InboxContents> MeasureAsync(int most, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
