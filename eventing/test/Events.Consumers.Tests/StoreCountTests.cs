using Microsoft.Extensions.Time.Testing;

using Rocket.Surgery.LaunchPad.Events;

namespace Events.Consumers.Tests;

/// <summary>
///     How long a number is an answer, for the gauges, which are counted for, and for a health check, which asks whenever somebody calls it. The
///     outbox and the inbox count with the same code.
/// </summary>
public class StoreCountTests : IDisposable
{
    private static readonly TimeSpan _interval = TimeSpan.FromMinutes(1);

    private readonly FakeTimeProvider _time = new();
    private readonly List<string> _failures = [];
    private readonly StoreCount<string> _count;
    private Exception? _error;
    private int _counted;

    public StoreCountTests() =>
        _count = new(
            "launches",
            _interval,
            _time,
            _ => _error is { } error ? Task.FromException<string>(error) : Task.FromResult($"{++_counted}"),
            (error, name) => _failures.Add($"{name}: {error.Message}")
        );

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    // Anybody can call a health check, as often as they like.
    [Test]
    public async Task Should_Count_Once_In_An_Interval_For_Whoever_Asks()
    {
        await ( await _count.GetAsync(Cancellation) ).Should().BeEqualTo("1");
        _time.Advance(_interval - TimeSpan.FromTicks(1));
        await ( await _count.GetAsync(Cancellation) ).Should().BeEqualTo("1");

        _time.Advance(TimeSpan.FromTicks(1));

        await ( await _count.GetAsync(Cancellation) ).Should().BeEqualTo("2");
    }

    [Test]
    public async Task Should_Count_Again_For_The_Gauges_Within_The_Interval()
    {
        await _count.GetAsync(Cancellation);

        await _count.RefreshAsync(_interval, Cancellation);

        await _count.Last.Should().BeEqualTo("2");
    }

    // A timer may run once an hour. Somebody who asks in between doesn't know that, and must not make the gauges end early.
    [Test]
    public async Task Should_Keep_A_Number_For_As_Long_As_The_Gauges_Need_It_When_Somebody_Else_Asks()
    {
        await _count.RefreshAsync(TimeSpan.FromHours(1), Cancellation);
        _time.Advance(TimeSpan.FromMinutes(10));
        await ( await _count.GetAsync(Cancellation) ).Should().BeEqualTo("2");

        _time.Advance(TimeSpan.FromHours(3) - TimeSpan.FromTicks(1));
        await _count.Last.Should().BeEqualTo("2");
        _time.Advance(TimeSpan.FromTicks(1));

        await _count.Last.Should().BeNull();
    }

    [Test]
    public async Task Should_Fail_For_Whoever_Asks_And_Say_Why_Once()
    {
        await _count.GetAsync(Cancellation);
        LoseDatabase();
        _time.Advance(_interval);

        await Assert.That(() => _count.GetAsync(Cancellation)).Throws<InvalidOperationException>();
        await Assert.That(() => _count.GetAsync(Cancellation)).Throws<InvalidOperationException>();
        await _count.RefreshAsync(_interval, Cancellation);

        await _count.Last.Should().BeNull();
        await _failures.Should().BeEquivalentTo(["launches: The database is away"]);
    }

    // The application stops, which is nobody's mistake.
    [Test]
    public async Task Should_Say_Nothing_When_It_Is_Cancelled()
    {
        using var stopped = new CancellationTokenSource();
        await stopped.CancelAsync();

        await _count.RefreshAsync(_interval, stopped.Token);

        await _counted.Should().BeEqualTo(0);
        await _failures.Should().BeEmpty();
    }

    private void LoseDatabase() => _error = new InvalidOperationException("The database is away");

    public void Dispose()
    {
        _count.Dispose();
        GC.SuppressFinalize(this);
    }
}
