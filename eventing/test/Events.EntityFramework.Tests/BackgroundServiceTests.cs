using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Rocket.Surgery.LaunchPad.Events;

namespace Events.EntityFramework.Tests;

/// <summary>
///     The outbox and the inbox each have a background service, so an application that has both turns either off without the other. It needs no
///     database.
/// </summary>
public class BackgroundServiceTests
{
    // So that a service that does nothing fails its test and doesn't hold it up.
    private static readonly TimeSpan _limit = TimeSpan.FromSeconds(30);

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    // What a timer does instead. The stores are checked all the same, as the application can't do without them.
    [Test]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(false, false)]
    public async Task Should_Leave_To_The_Application_What_It_Turned_Off(bool sends, bool cleans)
    {
        var (outbox, inbox) = (new Outbox(), new Inbox());
        using var host = Build(
            services =>
            {
                services.Configure<OutboxOptions>(options => options.SendInBackground = sends);
                services.Configure<InboxOptions>(options => options.CleanInBackground = cleans);
                services.TryAddOutbox("launches", _ => outbox);
                services.TryAddInbox("launches", _ => inbox);
            }
        );

        await host.StartAsync(Cancellation);
        if (sends) await outbox.Read.Task.WaitAsync(_limit, Cancellation);
        if (cleans) await inbox.Cleaned.Task.WaitAsync(_limit, Cancellation);

        // A service that runs has a task from the moment it is started.
        await host.Services.GetServices<IHostedService>()
                  .OfType<BackgroundService>()
                  .Where(service => service.ExecuteTask is { })
                  .Select(service => service.GetType().Name)
                  .Should()
                  .BeEquivalentTo(["OutboxMonitorService", "InboxMonitorService", .. sends ? ["OutboxBackgroundService"] : Array.Empty<string>(), .. cleans ? ["InboxBackgroundService"] : Array.Empty<string>()]);
        await host.StopAsync(Cancellation);
        await (outbox.Verified, inbox.Verified).Should().BeEqualTo((1, 1));
    }

    private static IHost Build(Action<IServiceCollection> configure)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        configure(builder.Services);
        return builder.Build();
    }

    private sealed class Outbox : IOutboxStore
    {
        public int Verified { get; private set; }

        public Guid? Holder { get; private set; }

        public TaskCompletionSource Read { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task VerifyAsync(CancellationToken cancellationToken)
        {
            Verified++;
            return Task.CompletedTask;
        }

        public Task<bool> TakeLeaseAsync(Guid holder, TimeSpan duration, CancellationToken cancellationToken)
        {
            Holder = holder;
            return Task.FromResult(true);
        }

        public Task ReleaseLeaseAsync(Guid holder, CancellationToken cancellationToken)
        {
            Holder = null;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<OutboxMessage>> ReadAsync(int count, IReadOnlyCollection<OutboxRoute> except, CancellationToken cancellationToken)
        {
            Read.TrySetResult();
            return Task.FromResult<IReadOnlyList<OutboxMessage>>([]);
        }

        public Task DeleteAsync(IReadOnlyCollection<OutboxMessage> messages, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task RefuseAsync(OutboxMessage message, string reason, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task FailAsync(OutboxMessage message, bool isReported, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<OutboxMessage>> ReadRefusedAsync(int count, OutboxMessage? after, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<int> ResendRefusedAsync(string? eventId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<int> DeleteRefusedAsync(TimeSpan retention, int count, CancellationToken cancellationToken) => Task.FromResult(0);

        public Task<OutboxBacklog> MeasureAsync(int most, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class Inbox : IInboxStore
    {
        public int Verified { get; private set; }

        public TaskCompletionSource Cleaned { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task VerifyAsync(CancellationToken cancellationToken)
        {
            Verified++;
            return Task.CompletedTask;
        }

        public Task<int> DeleteAsync(TimeSpan retention, int count, CancellationToken cancellationToken)
        {
            Cleaned.TrySetResult();
            return Task.FromResult(0);
        }

        public Task<InboxContents> MeasureAsync(int most, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
