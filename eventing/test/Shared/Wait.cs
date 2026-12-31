using System.Runtime.CompilerServices;

using Microsoft.Extensions.Time.Testing;

namespace Rocket.Surgery.LaunchPad.Tests;

/// <summary>Waits for what happens in the background. A test never waits for a time to pass in which it should have happened.</summary>
internal static class Wait
{
    /// <summary>How long anything may take. Only a test that fails waits for it.</summary>
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    /// <summary>Waits until something is so. It isn't asked again after that, as asking may change something.</summary>
    /// <exception cref="TimeoutException">It was not so in time.</exception>
    public static async Task Until(Func<Task<bool>> condition, CancellationToken cancellationToken, [CallerArgumentExpression(nameof(condition))] string? what = null)
    {
        var start = TimeProvider.System.GetTimestamp();
        while (!await condition())
        {
            if (TimeProvider.System.GetElapsedTime(start) > Limit) throw new TimeoutException($"It did not happen in {Limit.TotalSeconds:0} seconds: {what}");
            await Task.Delay(10, cancellationToken);
        }
    }

    /// <inheritdoc cref="Until(Func{Task{bool}}, CancellationToken, string?)" />
    public static Task Until(Func<bool> condition, CancellationToken cancellationToken, [CallerArgumentExpression(nameof(condition))] string? what = null) =>
        Until(() => Task.FromResult(condition()), cancellationToken, what);

    /// <summary>
    ///     Moves the clock until something is so. Whatever waits in the application can begin to wait at any moment, so it isn't moved once. Nobody
    ///     knows how far it was moved then: where that matters, a <see cref="WaitedClock" /> says when it is waited for.
    /// </summary>
    /// <exception cref="TimeoutException">It was not so in time.</exception>
    public static Task Until(Func<bool> condition, FakeTimeProvider time, CancellationToken cancellationToken, [CallerArgumentExpression(nameof(condition))] string? what = null) =>
        Until(
            () =>
            {
                if (condition()) return true;
                time.Advance(TimeSpan.FromSeconds(1));
                return false;
            },
            cancellationToken,
            what
        );
}
