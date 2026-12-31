using Microsoft.Extensions.Time.Testing;

using Rocket.Surgery.LaunchPad.Events;

namespace Events.Producers.Tests;

/// <summary>
///     What a sender knows of its lease without asking. It has to give it up in its own mind no later than the store does, or two senders send at
///     once.
/// </summary>
public class HeldLeaseTests
{
    private static readonly TimeSpan _second = TimeSpan.FromSeconds(1);

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Ask_Only_When_Too_Little_Is_Left()
    {
        var time = new FakeTimeProvider();
        var outbox = new MemoryOutbox(time);
        var lease = new HeldLease(outbox, TimeSpan.FromMinutes(1), time);

        await ( await lease.HoldAsync(_second, Cancellation) ).Should().BeEqualTo(LeaseAnswer.Held);
        await ( await lease.HoldAsync(_second, Cancellation) ).Should().BeEqualTo(LeaseAnswer.Held);
        await ( await lease.RenewAsync(_second, Cancellation) ).Should().BeEqualTo(LeaseAnswer.Held);
        await outbox.LeasesTaken.Should().BeEqualTo(1);

        time.Advance(TimeSpan.FromSeconds(59));
        await ( await lease.RenewAsync(_second, Cancellation) ).Should().BeEqualTo(LeaseAnswer.Held);
        await outbox.LeasesTaken.Should().BeEqualTo(1);
        time.Advance(TimeSpan.FromTicks(1));
        await ( await lease.RenewAsync(_second, Cancellation) ).Should().BeEqualTo(LeaseAnswer.Held);
        await outbox.LeasesTaken.Should().BeEqualTo(2);

        // No lease is longer than itself.
        await ( await lease.HoldAsync(TimeSpan.FromSeconds(61), Cancellation) ).Should().BeEqualTo(LeaseAnswer.TooLate);
        await outbox.LeasesTaken.Should().BeEqualTo(4);
    }

    [Test]
    public async Task Should_Leave_A_Lease_To_The_One_That_Has_It()
    {
        var outbox = new MemoryOutbox();
        var (first, second) = (new HeldLease(outbox, TimeSpan.FromMinutes(1), TimeProvider.System), new HeldLease(outbox, TimeSpan.FromMinutes(1), TimeProvider.System));

        await first.HoldAsync(_second, Cancellation);
        await ( await second.HoldAsync(_second, Cancellation) ).Should().BeEqualTo(LeaseAnswer.Elsewhere);
        await second.ReleaseAsync(Cancellation);
        await outbox.Holder.HasValue.Should().BeTrue();

        await first.ReleaseAsync(Cancellation);
        await ( await second.HoldAsync(_second, Cancellation) ).Should().BeEqualTo(LeaseAnswer.Held);
    }

    // Another sender may have had it in between, and sent what this one has read.
    [Test]
    public async Task Should_Not_Renew_A_Lease_That_Ended()
    {
        var time = new FakeTimeProvider();
        var outbox = new MemoryOutbox(time);
        var lease = new HeldLease(outbox, TimeSpan.FromMinutes(1), time);
        await lease.HoldAsync(_second, Cancellation);

        time.Advance(TimeSpan.FromMinutes(1));

        await ( await lease.RenewAsync(TimeSpan.Zero, Cancellation) ).Should().BeEqualTo(LeaseAnswer.TooLate);
        await outbox.LeasesTaken.Should().BeEqualTo(1);
    }

    // Only renewing is refused then. The store knows whether another has it.
    [Test]
    public async Task Should_Ask_Again_For_A_Lease_That_Ended()
    {
        var time = new FakeTimeProvider();
        var outbox = new MemoryOutbox(time);
        var lease = new HeldLease(outbox, TimeSpan.FromMinutes(1), time);
        await lease.HoldAsync(_second, Cancellation);
        time.Advance(TimeSpan.FromMinutes(1));

        await ( await lease.HoldAsync(_second, Cancellation) ).Should().BeEqualTo(LeaseAnswer.Held);

        await outbox.LeasesTaken.Should().BeEqualTo(2);
        await ( await lease.RenewAsync(_second, Cancellation) ).Should().BeEqualTo(LeaseAnswer.Held);
    }

    // The background service and a timer of one application can both give it up, and another instance may have it by then.
    [Test]
    public async Task Should_Give_Up_A_Lease_Once()
    {
        var releases = 0;
        var outbox = new MemoryOutbox
        {
            Before = (question, _) =>
            {
                if (question == nameof(IOutboxStore.ReleaseLeaseAsync)) releases++;
                return Task.CompletedTask;
            },
        };
        var lease = new HeldLease(outbox, TimeSpan.FromMinutes(1), TimeProvider.System);
        await lease.ReleaseAsync(Cancellation);
        await releases.Should().BeEqualTo(0);
        await lease.HoldAsync(_second, Cancellation);

        await lease.ReleaseAsync(Cancellation);
        await lease.ReleaseAsync(Cancellation);

        await releases.Should().BeEqualTo(1);
        await ( await lease.RenewAsync(_second, Cancellation) ).Should().BeEqualTo(LeaseAnswer.Elsewhere);
    }

    // The store counts from when it wrote the lease, which is after the question. What the question took is never counted twice.
    [Test]
    public async Task Should_Count_From_Before_It_Asked()
    {
        var time = new FakeTimeProvider();
        var outbox = new MemoryOutbox(time) { Before = (_, _) => Wait(time, TimeSpan.FromSeconds(20)) };
        var lease = new HeldLease(outbox, TimeSpan.FromMinutes(1), time);

        await ( await lease.HoldAsync(TimeSpan.FromSeconds(40), Cancellation) ).Should().BeEqualTo(LeaseAnswer.Held);
        await outbox.LeasesTaken.Should().BeEqualTo(1);
        await ( await lease.RenewAsync(TimeSpan.FromSeconds(41), Cancellation) ).Should().BeEqualTo(LeaseAnswer.TooLate);
    }

    // The store gave it the lease, and the answer never came. Without a word the others would wait for the whole of it.
    [Test]
    public async Task Should_Give_Up_A_Lease_It_May_Have()
    {
        var outbox = new MemoryOutbox();
        var other = new HeldLease(outbox, TimeSpan.FromHours(1), TimeProvider.System);
        var lease = new HeldLease(new LostAnswer(outbox), TimeSpan.FromHours(1), TimeProvider.System);

        await Assert.That(() => lease.HoldAsync(_second, Cancellation)).Throws<TimeoutException>();
        await lease.IsInDoubt.Should().BeTrue();
        await ( await other.HoldAsync(_second, Cancellation) ).Should().BeEqualTo(LeaseAnswer.Elsewhere);

        await lease.ReleaseAsync(Cancellation);

        await lease.IsInDoubt.Should().BeFalse();
        await ( await other.HoldAsync(_second, Cancellation) ).Should().BeEqualTo(LeaseAnswer.Held);
    }

    // An application that stops waits for a lease it has, and not for long for one it may have.
    [Test]
    public async Task Should_Wait_For_A_Store_That_Is_Away_Only_While_It_Has_The_Lease()
    {
        var time = new FakeTimeProvider();
        var outbox = new MemoryOutbox(time);
        var (held, inDoubt) = (new HeldLease(outbox, TimeSpan.FromHours(1), time), new HeldLease(new LostAnswer(outbox), TimeSpan.FromHours(1), time));
        await Assert.That(() => inDoubt.HoldAsync(_second, Cancellation)).Throws<TimeoutException>();
        await inDoubt.ReleaseAsync(Cancellation);
        await Assert.That(() => inDoubt.HoldAsync(_second, Cancellation)).Throws<TimeoutException>();
        outbox.GiveLeaseToAnother();
        await outbox.ReleaseLeaseAsync(outbox.Holder!.Value, Cancellation);
        await held.HoldAsync(_second, Cancellation);
        outbox.Before = (_, token) => Task.Delay(Timeout.Infinite, token);
        using var stopped = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);

        var (releasing, givingUp) = (held.ReleaseAsync(stopped.Token), inDoubt.ReleaseAsync(stopped.Token));
        time.Advance(TimeSpan.FromSeconds(5));

        await Assert.That(() => givingUp).Throws<OperationCanceledException>();
        await releasing.IsCompleted.Should().BeFalse();
        await stopped.CancelAsync();
        await Assert.That(() => releasing).Throws<OperationCanceledException>();
    }

    private static Task Wait(FakeTimeProvider time, TimeSpan duration)
    {
        time.Advance(duration);
        return Task.CompletedTask;
    }

    private sealed class LostAnswer(MemoryOutbox outbox) : IOutboxStore
    {
        public async Task<bool> TakeLeaseAsync(Guid holder, TimeSpan duration, CancellationToken cancellationToken)
        {
            await outbox.TakeLeaseAsync(holder, duration, cancellationToken);
            throw new TimeoutException("the connection was lost");
        }

        public Task ReleaseLeaseAsync(Guid holder, CancellationToken cancellationToken) => outbox.ReleaseLeaseAsync(holder, cancellationToken);

        public Task VerifyAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<OutboxMessage>> ReadAsync(int count, IReadOnlyCollection<OutboxRoute> except, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task DeleteAsync(IReadOnlyCollection<OutboxMessage> messages, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task RefuseAsync(OutboxMessage message, string reason, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task FailAsync(OutboxMessage message, bool isReported, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<OutboxMessage>> ReadRefusedAsync(int count, OutboxMessage? after, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<int> ResendRefusedAsync(string? eventId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<int> DeleteRefusedAsync(TimeSpan retention, int count, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<OutboxBacklog> MeasureAsync(int most, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
