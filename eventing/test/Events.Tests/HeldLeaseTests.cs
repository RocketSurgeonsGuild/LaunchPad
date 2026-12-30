using Rocket.Surgery.LaunchPad.Events;

namespace Events.Tests;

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
        var outbox = new MemoryOutbox();
        var lease = new HeldLease(outbox, TimeSpan.FromMinutes(1));

        await ( await lease.HoldAsync(_second, Cancellation) ).Should().BeEqualTo(LeaseAnswer.Held);
        await ( await lease.HoldAsync(_second, Cancellation) ).Should().BeEqualTo(LeaseAnswer.Held);
        await ( await lease.RenewAsync(_second, Cancellation) ).Should().BeEqualTo(LeaseAnswer.Held);
        await outbox.LeasesTaken.Should().BeEqualTo(1);

        // No lease is longer than itself: this one has already lasted for a moment, however short.
        await ( await lease.HoldAsync(TimeSpan.FromMinutes(1), Cancellation) ).Should().BeEqualTo(LeaseAnswer.TooLate);
        await outbox.LeasesTaken.Should().BeEqualTo(3);
    }

    [Test]
    public async Task Should_Leave_A_Lease_To_The_One_That_Has_It()
    {
        var outbox = new MemoryOutbox();
        var (first, second) = (new HeldLease(outbox, TimeSpan.FromMinutes(1)), new HeldLease(outbox, TimeSpan.FromMinutes(1)));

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
        var outbox = new MemoryOutbox();
        var lease = new HeldLease(outbox, TimeSpan.FromMilliseconds(100));
        await lease.HoldAsync(TimeSpan.Zero, Cancellation);
        await lease.HoldAsync(TimeSpan.FromMilliseconds(1), Cancellation);
        var taken = outbox.LeasesTaken;

        await Task.Delay(150, Cancellation);

        await ( await lease.RenewAsync(TimeSpan.Zero, Cancellation) ).Should().BeEqualTo(LeaseAnswer.TooLate);
        await outbox.LeasesTaken.Should().BeEqualTo(taken);
    }

    // The store gave it the lease, and the answer never came. Without a word the others would wait for the whole of it.
    [Test]
    public async Task Should_Give_Up_A_Lease_It_May_Have()
    {
        var outbox = new MemoryOutbox();
        var other = new HeldLease(outbox, TimeSpan.FromHours(1));
        var lease = new HeldLease(new LostAnswer(outbox), TimeSpan.FromHours(1));

        await Assert.That(() => lease.HoldAsync(_second, Cancellation)).Throws<TimeoutException>();
        await lease.IsInDoubt.Should().BeTrue();
        await ( await other.HoldAsync(_second, Cancellation) ).Should().BeEqualTo(LeaseAnswer.Elsewhere);

        await lease.ReleaseAsync(Cancellation);

        await lease.IsInDoubt.Should().BeFalse();
        await ( await other.HoldAsync(_second, Cancellation) ).Should().BeEqualTo(LeaseAnswer.Held);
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
    }
}
