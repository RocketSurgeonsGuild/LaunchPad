using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

using Rocket.Surgery.LaunchPad.Events;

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

        await host.Services.GetServices<IHostedService>().Select(service => service.GetType()).Should().BeEquivalentTo([typeof(InboxBackgroundService)]);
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
        var (inbox, time) = (new Inbox(), new FakeTimeProvider());
        using var host = Build(services => services.AddSingleton<TimeProvider>(time).Configure<InboxOptions>(options => options.CleaningInterval = TimeSpan.FromHours(3)).TryAddInbox("launches", _ => inbox));
        await host.StartAsync(Cancellation);
        await inbox.Cleaned.Task.WaitAsync(_limit, Cancellation);
        var start = time.GetUtcNow();

        // It begins to wait a moment after it cleaned, so the clock is moved until it has.
        using var limit = new CancellationTokenSource(_limit);
        while (inbox.Runs == 1)
        {
            time.Advance(TimeSpan.FromMinutes(30));
            await Task.Delay(5, limit.Token);
        }

        await host.StopAsync(Cancellation);
        await ( time.GetUtcNow() - start ).Should().BeGreaterThanOrEqualTo(TimeSpan.FromHours(3));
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
    }
}
