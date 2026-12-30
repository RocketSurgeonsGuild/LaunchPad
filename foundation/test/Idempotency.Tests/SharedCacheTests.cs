using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;

namespace Idempotency.Tests;

/// <summary>
///     The default store where HybridCache has a distributed cache behind its memory, which other instances read and which takes its time to write.
/// </summary>
public class SharedCacheTests
{
    private static Task<ServiceProvider> Host(SlowCache cache) => IdempotencyBehaviorTests.Services(services => services.AddSingleton<IDistributedCache>(cache));

    // The entry that says the request runs is written before its handler starts: written later, it would bring the released key back.
    [Test]
    public async Task Should_Release_The_Key_Of_A_Request_That_Throws_At_Once()
    {
        var cache = new SlowCache();
        await using var services = await Host(cache);

        await Assert.That(async () => await IdempotencyBehaviorTests.Send(services, new LaunchRocket.Request("broken") { Key = "shared-1" })).Throws<InvalidOperationException>();
        await cache.WhenWritten();

        await Assert.That(async () => await IdempotencyBehaviorTests.Send(services, new LaunchRocket.Request("broken") { Key = "shared-1" })).Throws<InvalidOperationException>();
        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
    }

    // Written later, it would replace the answer.
    [Test]
    public async Task Should_Replay_The_Answer_On_Another_Instance()
    {
        var cache = new SlowCache();
        await using var one = await Host(cache);
        await using var other = await Host(cache);

        var first = await IdempotencyBehaviorTests.Send(one, new LaunchRocket.Request("Falcon") { Key = "shared-2" });
        await cache.WhenWritten();
        var retried = await IdempotencyBehaviorTests.Send(other, new LaunchRocket.Request("Falcon") { Key = "shared-2" });

        await ( retried.Value as Launch ).Should().BeEqualTo(first.Value as Launch);
        await other.GetRequiredService<Handled>().Count.Should().BeEqualTo(0);
    }

    // Like a cache in a network: what is written is there a moment later, and what is removed is gone at once.
    private sealed class SlowCache : IDistributedCache
    {
        private readonly ConcurrentDictionary<string, byte[]> _entries = new();
        private readonly ConcurrentBag<Task> _writes = [];

        public async Task WhenWritten()
        {
            // HybridCache may only be about to write.
            await Task.Delay(200);
            await Task.WhenAll(_writes);
        }

        public async Task<byte[]?> GetAsync(string key, CancellationToken token = default)
        {
            await Task.Delay(20, CancellationToken.None);
            return _entries.GetValueOrDefault(key);
        }

        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
        {
            // The entry of a request that runs takes longest, so when it isn't waited for it lands after the answer, which names the rocket.
            var write = Write(value.AsSpan().IndexOf("Falcon"u8) < 0 ? 150 : 10);
            _writes.Add(write);
            return write;

            async Task Write(int delay)
            {
                await Task.Delay(delay, CancellationToken.None);
                _entries[key] = value;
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
