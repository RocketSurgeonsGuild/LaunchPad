using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Foundation;

using ZiggyCreatures.Caching.Fusion;

namespace Idempotency.Tests;

/// <summary>
///     The default store where its cache has a distributed cache behind its memory, which other instances read and which takes its time to write.
/// </summary>
public class SharedCacheTests
{
    private static Task<ServiceProvider> Host(SlowCache cache) => IdempotencyBehaviorTests.Services(services => services.AddSingleton<IDistributedCache>(cache));

    private static Task<ServiceProvider> Host(SlowCache cache, TimeSpan inUse) => IdempotencyBehaviorTests.Services(
        services => services.AddSingleton<IDistributedCache>(cache).Configure<IdempotencyOptions>(options => options.InUseExpiration = inUse)
    );

    // The entry that says the request runs is written before its handler starts: written later, it would bring the released key back.
    [Test]
    public async Task Should_Release_The_Key_Of_A_Request_That_Throws_At_Once()
    {
        var cache = new SlowCache();
        await using var services = await Host(cache);

        await Assert.That(async () => await IdempotencyBehaviorTests.Send(services, new LaunchRocket.Request("broken") { IdempotencyKey = new("shared-1") })).Throws<InvalidOperationException>();
        await cache.WhenWritten();

        await Assert.That(async () => await IdempotencyBehaviorTests.Send(services, new LaunchRocket.Request("broken") { IdempotencyKey = new("shared-1") })).Throws<InvalidOperationException>();
        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
    }

    // Written later, it would replace the answer.
    [Test]
    public async Task Should_Replay_The_Answer_On_Another_Instance()
    {
        var cache = new SlowCache();
        await using var one = await Host(cache);
        await using var other = await Host(cache);

        var first = await IdempotencyBehaviorTests.Send(one, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("shared-2") });
        await cache.WhenWritten();
        var retried = await IdempotencyBehaviorTests.Send(other, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("shared-2") });

        await ( retried.Value as Launch ).Should().BeEqualTo(first.Value as Launch);
        await other.GetRequiredService<Handled>().Count.Should().BeEqualTo(0);
    }

    // The other instance finds no entry, and one a moment later: it must not go on answering from what it saw then.
    [Test]
    public async Task Should_Replay_The_Answer_Where_The_Key_Was_Seen_In_Use()
    {
        var cache = new SlowCache();
        await using var one = await Host(cache);
        var first = Task.FromResult<HoldLaunch.Result>(new Conflict("Not begun."));
        // The cache is read outside of the test's context.
        var cancellation = TestContext.Current!.Execution.CancellationToken;
        var late = new LateCache(
            cache,
            async () =>
            {
                first = IdempotencyBehaviorTests.Send(one, new HoldLaunch.Request("Falcon") { IdempotencyKey = new("shared-3") }, cancellation);
                await one.GetRequiredService<Gate>().Entered.Task;
            }
        );
        await using var other = await IdempotencyBehaviorTests.Services(services => services.AddSingleton<IDistributedCache>(late));

        var during = await IdempotencyBehaviorTests.Send(other, new HoldLaunch.Request("Falcon") { IdempotencyKey = new("shared-3") });
        await ( during.Value as Conflict ).Should().NotBeNull();

        one.GetRequiredService<Gate>().Released.SetResult();
        var answered = await first;
        await cache.WhenWritten();
        var after = await IdempotencyBehaviorTests.Send(other, new HoldLaunch.Request("Falcon") { IdempotencyKey = new("shared-3") });

        await ( after.Value as Launch ).Should().BeEqualTo(answered.Value as Launch);
        await one.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
        await other.GetRequiredService<Handled>().Count.Should().BeEqualTo(0);
    }

    [Test]
    public async Task Should_Share_An_Answer_Whatever_The_Application_Does_With_Its_Own_Entries()
    {
        var cache = new SlowCache();
        void configure(IServiceCollection services) => services
           .AddSingleton<IDistributedCache>(cache)
           .AddFusionCache()
           .WithDefaultEntryOptions(new FusionCacheEntryOptions { SkipMemoryCacheRead = true, SkipMemoryCacheWrite = true, SkipDistributedCacheRead = true, SkipDistributedCacheWrite = true });
        await using var one = await IdempotencyBehaviorTests.Services(configure);
        await using var other = await IdempotencyBehaviorTests.Services(configure);

        var first = await IdempotencyBehaviorTests.Send(one, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("shared-6") });
        await cache.WhenWritten();

        await ( ( await IdempotencyBehaviorTests.Send(one, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("shared-6") }) ).Value as Launch ).Should().BeEqualTo(first.Value as Launch);
        await ( ( await IdempotencyBehaviorTests.Send(other, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("shared-6") }) ).Value as Launch ).Should().BeEqualTo(first.Value as Launch);
    }

    // The key's time is over on both, and the retry's entry is in the memory of its own instance: what the first one stored since is only in the
    // distributed cache. A retry that fails must not remove it, and one that answers must not replace it.
    [Test]
    [Arguments("breaks")]
    [Arguments("refuses")]
    [Arguments("launches")]
    public async Task Should_Keep_The_First_Answer_Whatever_Becomes_Of_A_Retry_On_Another_Instance(string retry)
    {
        var cache = new SlowCache();
        var inUse = TimeSpan.FromSeconds(1);
        // The first instance forgets its key soon, and the other one's stays in use until its handler is done.
        await using var one = await Host(cache, inUse);
        await using var other = await Host(cache, TimeSpan.FromMinutes(5));
        var request = new PlanLaunch.Request("Falcon") { IdempotencyKey = new("shared-7") };

        var first = IdempotencyBehaviorTests.Send(one, request);
        await one.GetRequiredService<Handled>().Until(1);
        await cache.WhenWritten();
        var second = await Begin();
        await cache.WhenWritten();

        one.GetRequiredService<Plan>().Of(0).SetResult("launches");
        var launched = ( await first ).Value as Launch;
        await launched.Should().NotBeNull();
        await cache.WhenWritten();
        // The answer counts at once, also where the key is still in use.
        await ( ( await IdempotencyBehaviorTests.Send(other, request) ).Value as Launch ).Should().BeEqualTo(launched);

        other.GetRequiredService<Plan>().Of(0).SetResult(retry);
        if (retry == "breaks") await Assert.That(async () => await second).Throws<InvalidOperationException>();
        else await second;
        await cache.WhenWritten();

        await ( ( await IdempotencyBehaviorTests.Send(other, request) ).Value as Launch ).Should().BeEqualTo(launched);
        await ( ( await IdempotencyBehaviorTests.Send(one, request) ).Value as Launch ).Should().BeEqualTo(launched);
        await using var third = await Host(cache);
        await ( ( await IdempotencyBehaviorTests.Send(third, request) ).Value as Launch ).Should().BeEqualTo(launched);

        // It is answered Conflict until the time of the first is over.
        async Task<Task<PlanLaunch.Result>> Begin()
        {
            while (true)
            {
                var sent = IdempotencyBehaviorTests.Send(other, request);
                if (await Task.WhenAny(sent, other.GetRequiredService<Handled>().Until(1)) != sent) return sent;
                await ( ( await sent ).Value as Conflict ).Should().NotBeNull();
                await Task.Delay(100);
            }
        }
    }

    // Reads the first entry of a key before something happens, and answers after it.
    private sealed class LateCache(IDistributedCache cache, Func<Task> meanwhile) : IDistributedCache
    {
        private int _read;

        public async Task<byte[]?> GetAsync(string key, CancellationToken token = default)
        {
            var entry = await cache.GetAsync(key, token);
            if (key.Contains("launchpad-idempotency:", StringComparison.Ordinal) && Interlocked.Exchange(ref _read, 1) == 0) await meanwhile();
            return entry;
        }

        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) => cache.SetAsync(key, value, options, token);
        public Task RemoveAsync(string key, CancellationToken token = default) => cache.RemoveAsync(key, token);
        public Task RefreshAsync(string key, CancellationToken token = default) => cache.RefreshAsync(key, token);
        public byte[]? Get(string key) => cache.Get(key);
        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => cache.Set(key, value, options);
        public void Remove(string key) => cache.Remove(key);
        public void Refresh(string key) => cache.Refresh(key);
    }

    // Like a cache in a network: what is written is there a moment later, and what is removed is gone at once.
    private sealed class SlowCache : IDistributedCache
    {
        private readonly ConcurrentDictionary<string, (byte[] Value, DateTimeOffset End)> _entries = new();
        private readonly ConcurrentBag<Task> _writes = [];

        public async Task WhenWritten()
        {
            // The cache may only be about to write.
            await Task.Delay(200);
            await Task.WhenAll(_writes);
        }

        public async Task<byte[]?> GetAsync(string key, CancellationToken token = default)
        {
            await Task.Delay(20, CancellationToken.None);
            return _entries.TryGetValue(key, out var entry) && entry.End > DateTimeOffset.UtcNow ? entry.Value : null;
        }

        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
        {
            // The entry of a request that runs takes longest, so when it isn't waited for it lands after the answer, which names the rocket.
            var end = options.AbsoluteExpiration ?? ( options.AbsoluteExpirationRelativeToNow is { } time ? DateTimeOffset.UtcNow + time : DateTimeOffset.MaxValue );
            var write = Write(value.AsSpan().IndexOf("Falcon"u8) < 0 ? 150 : 10);
            _writes.Add(write);
            return write;

            async Task Write(int delay)
            {
                await Task.Delay(delay, CancellationToken.None);
                _entries[key] = (value, end);
            }
        }

        public Task RemoveAsync(string key, CancellationToken token = default)
        {
            _entries.TryRemove(key, out _);
            return Task.CompletedTask;
        }

        public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;
        public byte[]? Get(string key) => throw new NotSupportedException();
        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => throw new NotSupportedException();
        public void Remove(string key) => throw new NotSupportedException();
        public void Refresh(string key) => throw new NotSupportedException();
    }
}
