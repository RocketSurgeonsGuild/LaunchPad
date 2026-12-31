using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Rocket.Surgery.LaunchPad.Events;

namespace Events.Producers.Tests;

/// <summary>
///     An outbox has a background service of its own, so an application that only sends events runs nothing that is about receiving them.
/// </summary>
public class OutboxBackgroundServiceTests
{
    // So that a service that does nothing fails its test and doesn't hold it up.
    private static readonly TimeSpan _limit = TimeSpan.FromSeconds(30);

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Only_Send_In_An_Application_With_An_Outbox()
    {
        var outbox = new Outbox();
        using var host = Build(services => services.TryAddOutbox("launches", _ => outbox));

        await host.Services.GetServices<IHostedService>().Select(service => service.GetType()).Should().BeEquivalentTo([typeof(EventPushQueue), typeof(OutboxMonitor), typeof(OutboxBackgroundService)]);
        await host.Services.GetServices<IInboxCleaner>().Should().BeEmpty();
        await host.StartAsync(Cancellation);
        await outbox.Read.Task.WaitAsync(_limit, Cancellation);
        await host.StopAsync(Cancellation);

        await outbox.Verified.Should().BeEqualTo(1);
        await outbox.Holder.Should().BeNull();
    }

    [Test]
    public async Task Should_Not_Start_With_An_Outbox_That_Can_Not_Be_Used()
    {
        using var host = Build(services => services.TryAddOutbox("launches", _ => new Outbox { Unusable = true }));

        await Assert.That(() => host.StartAsync(Cancellation)).Throws<NotSupportedException>().WithMessage("not this database");
    }

    private static IHost Build(Action<IServiceCollection> configure)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        configure(builder.Services);
        return builder.Build();
    }

    private sealed class Outbox : IOutboxStore
    {
        public bool Unusable { get; init; }

        public int Verified { get; private set; }

        public Guid? Holder { get; private set; }

        public TaskCompletionSource Read { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task VerifyAsync(CancellationToken cancellationToken)
        {
            Verified++;
            return Unusable ? Task.FromException(new NotSupportedException("not this database")) : Task.CompletedTask;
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
}
