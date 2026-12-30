using System.Runtime.CompilerServices;

using Microsoft.Extensions.Caching.Hybrid;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Idempotency.Tests;

/// <summary>What the default store does about one key happens one after another, and nothing of it stays once the key is not used.</summary>
public class KeyTurnTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    // HybridCache can't add an entry only where there is none, so two at once could both begin.
    [Test]
    public async Task Should_Let_One_In_At_A_Time_However_Many_Came_And_Went()
    {
        var cache = new WaitingCache();
        var store = new HybridCacheIdempotencyStore(cache);

        // Each call runs up to the cache, or to where it waits for its turn, before it returns.
        List<Task> reads = [Read(), Read(), Read()];
        for (var number = 1; number <= 5; number++)
        {
            await cache.Entered();
            // One that comes while others already wait.
            if (number <= 2) reads.Add(Read());
            await cache.Count.Should().BeEqualTo(number);
            cache.LetGo();
        }

        await Task.WhenAll(reads);
        await cache.Most.Should().BeEqualTo(1);

        Task Read() => store.GetAsync("one", Cancellation).AsTask();
    }

    [Test]
    public async Task Should_Not_Wait_For_Another_Key()
    {
        var cache = new WaitingCache();
        var store = new HybridCacheIdempotencyStore(cache);

        Task[] reads = [store.GetAsync("one", Cancellation).AsTask(), store.GetAsync("two", Cancellation).AsTask()];

        await cache.Count.Should().BeEqualTo(2);
        cache.LetGo();
        cache.LetGo();
        await Task.WhenAll(reads);
    }

    // Each request may have a key of its own, so what stays for one adds up for as long as the application runs.
    [Test]
    public async Task Should_Keep_Nothing_Of_A_Key_That_Nobody_Uses()
    {
        var cache = new WaitingCache();
        var store = new HybridCacheIdempotencyStore(cache);
        var keys = Enumerable.Range(0, 3).Select(_ => Use(store, cache)).ToArray();

        for (var turn = 0; turn < 50 && keys.Any(static key => key.IsAlive); turn++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await Task.Delay(10, Cancellation);
        }

        await keys.Count(static key => key.IsAlive).Should().BeEqualTo(0);
        GC.KeepAlive(store);
    }

    // Not async, as a state machine would hold the key. One reads, and one that waits for it goes away.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference Use(HybridCacheIdempotencyStore store, WaitingCache cache)
    {
        var key = Guid.NewGuid().ToString();
        using var caller = new CancellationTokenSource();
        var first = store.GetAsync(key, CancellationToken.None).AsTask();
        var second = store.GetAsync(key, caller.Token).AsTask();
        caller.Cancel();
        try
        {
            second.GetAwaiter().GetResult();
            throw new InvalidOperationException("The second didn't wait.");
        }
        catch (OperationCanceledException)
        {
            // It went away.
        }

        cache.LetGo();
        first.GetAwaiter().GetResult();
        return new(key);
    }

    /// <summary>A cache that is empty, and answers a read when the test says so.</summary>
    private sealed class WaitingCache : HybridCache
    {
        private readonly SemaphoreSlim _answers = new(0);
        private readonly SemaphoreSlim _entered = new(0);
        private int _count;
        private int _inside;

        /// <summary>How many reads have come.</summary>
        public int Count => Volatile.Read(ref _count);

        /// <summary>How many there were at once.</summary>
        public int Most { get; private set; }

        /// <summary>Waits until one more read came.</summary>
        public Task Entered() => _entered.WaitAsync(TimeSpan.FromSeconds(30), Cancellation);

        public void LetGo() => _answers.Release();

        public override async ValueTask<T> GetOrCreateAsync<TState, T>(
            string key,
            TState state,
            Func<TState, CancellationToken, ValueTask<T>> factory,
            HybridCacheEntryOptions? options = null,
            IEnumerable<string>? tags = null,
            CancellationToken cancellationToken = default
        )
        {
            Most = Math.Max(Most, Interlocked.Increment(ref _inside));
            Interlocked.Increment(ref _count);
            _entered.Release();
            await _answers.WaitAsync(cancellationToken);
            Interlocked.Decrement(ref _inside);
            return default!;
        }

        public override ValueTask SetAsync<T>(string key, T value, HybridCacheEntryOptions? options = null, IEnumerable<string>? tags = null, CancellationToken cancellationToken = default) => default;

        public override ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default) => default;

        public override ValueTask RemoveByTagAsync(string tag, CancellationToken cancellationToken = default) => default;
    }
}
