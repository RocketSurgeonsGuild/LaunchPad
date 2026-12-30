using Azure.Messaging.ServiceBus;

using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions;

namespace Events.Consumers.AzureServiceBus.AzureFunctions.Tests;

/// <summary>
///     The lock of a message is renewed for as long as its delivery lasts, and a handler is told when it is lost.
/// </summary>
public class FunctionDeliveryTests
{
    private readonly FakeTimeProvider _time = new(new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero));
    private readonly Actions _actions = new();

    [Test]
    public async Task Should_Renew_The_Lock_Halfway()
    {
        await using var delivery = Delivery(TimeSpan.FromSeconds(60));

        await _actions.Renewed.Should().BeEqualTo(0);
        await Pass(TimeSpan.FromSeconds(29));
        await _actions.Renewed.Should().BeEqualTo(0);
        await Pass(TimeSpan.FromSeconds(1));
        await _actions.Until(1);
        await Pass(TimeSpan.FromSeconds(30));
        await _actions.Until(2);
        await delivery.Lost.IsCancellationRequested.Should().BeFalse();
    }

    // A busy worker gets the message long after the host locked it.
    [Test]
    [Arguments(2, 1)]
    [Arguments(0, 0)]
    [Arguments(-3, 0)]
    public async Task Should_Renew_In_Time_What_Has_Little_Of_Its_Lock_Left(int left, int renewedAfter)
    {
        await using var delivery = Delivery(TimeSpan.FromSeconds(left));

        await Pass(TimeSpan.FromSeconds(renewedAfter));

        await _actions.Until(1);
        await delivery.Lost.IsCancellationRequested.Should().BeFalse();
    }

    [Test]
    public async Task Should_Try_Again_Until_The_Lock_Ends()
    {
        _actions.Error = new TimeoutException("The host is away.");
        await using var delivery = Delivery(TimeSpan.FromSeconds(10));

        await Pass(TimeSpan.FromSeconds(5));
        await _actions.Until(1);
        await Pass(TimeSpan.FromSeconds(1));
        await _actions.Until(2);
        await delivery.Lost.IsCancellationRequested.Should().BeFalse();

        _actions.Error = null;
        await Pass(TimeSpan.FromSeconds(1));
        await _actions.Until(3);
        await Pass(TimeSpan.FromSeconds(4));

        await delivery.Lost.IsCancellationRequested.Should().BeFalse();
    }

    [Test]
    public async Task Should_Say_That_The_Lock_Is_Lost()
    {
        _actions.Error = new InvalidOperationException("The lock supplied is invalid.");
        await using var delivery = Delivery(TimeSpan.FromSeconds(10));

        for (var second = 0; second < 11; second++) await Pass(TimeSpan.FromSeconds(1));

        await delivery.Lost.IsCancellationRequested.Should().BeTrue();
    }

    [Test]
    public async Task Should_Stop_Renewing_When_It_Is_Done()
    {
        var delivery = Delivery(TimeSpan.FromSeconds(10));
        await delivery.DisposeAsync();

        await Pass(TimeSpan.FromMinutes(1));

        await _actions.Renewed.Should().BeEqualTo(0);
    }

    // A handler that never ends, and doesn't look at its token, keeps the event from the other instances no longer than that.
    [Test]
    public async Task Should_Stop_Renewing_For_A_Handler_That_Never_Ends()
    {
        await using var delivery = Delivery(TimeSpan.FromSeconds(10), maxRenewal: TimeSpan.FromSeconds(12));

        for (var second = 0; second < 16; second++) await Pass(TimeSpan.FromSeconds(1));
        var renewed = _actions.Renewed;
        await delivery.Lost.IsCancellationRequested.Should().BeFalse();
        for (var second = 0; second < 10; second++) await Pass(TimeSpan.FromSeconds(1));

        await delivery.Lost.IsCancellationRequested.Should().BeTrue();
        await _actions.Renewed.Should().BeEqualTo(renewed);
    }

    [Test]
    public async Task Should_Wait_For_The_Application_And_Count_The_Wait()
    {
        using var started = new CancellationTokenSource();
        await using var delivery = Delivery(TimeSpan.FromMinutes(5), maxDuration: TimeSpan.FromMinutes(4));

        var waiting = delivery.WaitAsync(started.Token);
        await Pass(TimeSpan.FromMinutes(1));
        await waiting.IsCompleted.Should().BeFalse();
        await started.CancelAsync();

        await ( await waiting ).Should().BeTrue();
        await delivery.MaxDuration.Should().BeEqualTo(TimeSpan.FromMinutes(3));
        await _actions.Settled.Should().BeEmpty();
    }

    [Test]
    public async Task Should_Give_The_Event_Back_When_The_Application_Stops_Before_It_Started()
    {
        using var stopping = new CancellationTokenSource();
        await using var delivery = Delivery(TimeSpan.FromMinutes(5), stopping: stopping.Token);

        var waiting = delivery.WaitAsync(new CancellationTokenSource().Token);
        await stopping.CancelAsync();

        await ( await waiting ).Should().BeFalse();
        await _actions.Settled.Should().BeEquivalentTo(["abandoned"]);
    }

    // A function that succeeds without having settled its message hides that the event is delivered again.
    [Test]
    public async Task Should_Fail_What_Was_Not_Settled()
    {
        await using var settled = Delivery(TimeSpan.FromMinutes(5));
        await settled.CompleteAsync();
        settled.ThrowIfNotSettled();

        await using var untouched = Delivery(TimeSpan.FromMinutes(5));
        await Assert.That(untouched.ThrowIfNotSettled).Throws<InvalidOperationException>();

        _actions.Error = new TimeoutException("The host is away.");
        await using var refused = Delivery(TimeSpan.FromMinutes(5));
        await Assert.That(refused.CompleteAsync).Throws<TimeoutException>();
        var error = await Assert.That(refused.ThrowIfNotSettled).Throws<InvalidOperationException>();
        await ( error!.InnerException is TimeoutException ).Should().BeTrue();
    }

    private FunctionDelivery Delivery(TimeSpan duration, TimeSpan? maxDuration = null, TimeSpan? maxRenewal = null, CancellationToken stopping = default) =>
        new(
            ServiceBusModelFactory.ServiceBusReceivedMessage(new("{}"), messageId: "one", lockedUntil: _time.GetUtcNow() + duration),
            _actions,
            maxDuration,
            maxRenewal ?? TimeSpan.FromHours(1),
            _time,
            NullLogger<FunctionDelivery>.Instance,
            stopping
        );

    // What waits for the time to pass goes on on the thread pool.
    private async Task Pass(TimeSpan time)
    {
        _time.Advance(time);
        await Task.Delay(50);
    }

    private sealed class Actions : ServiceBusMessageActions
    {
        private int _renewed;

        public int Renewed => _renewed;

        public Exception? Error { get; set; }

        public override Task RenewMessageLockAsync(ServiceBusReceivedMessage message, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _renewed);
            return Error is { } error ? Task.FromException(error) : Task.CompletedTask;
        }

        public List<string> Settled { get; } = [];

        public override Task CompleteMessageAsync(ServiceBusReceivedMessage message, CancellationToken cancellationToken = default) => Settle("completed");

        public override Task AbandonMessageAsync(ServiceBusReceivedMessage message, IDictionary<string, object>? propertiesToModify = null, CancellationToken cancellationToken = default) => Settle("abandoned");

        private Task Settle(string how)
        {
            if (Error is { } error) return Task.FromException(error);
            Settled.Add(how);
            return Task.CompletedTask;
        }

        public async Task Until(int renewed)
        {
            for (var i = 0; i < 100 && _renewed < renewed; i++) await Task.Delay(20);
            await _renewed.Should().BeEqualTo(renewed);
        }
    }
}
