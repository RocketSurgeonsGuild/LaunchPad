using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Foundation;

using static Idempotency.Tests.IdempotencyBehaviorTests;

namespace Idempotency.Tests;

/// <summary>The default store where the cache doesn't do what it is asked: the caller gets the answer, and the log says what is missing.</summary>
public class CacheLimitTests
{
    [Test]
    public async Task Should_Ask_The_Distributed_Cache_The_Application_Chose_For_HybridCache()
    {
        var log = new LogLines();
        await using var services = await Services(
            s => s.AddLogging(logging => logging.AddProvider(log))
                  .AddKeyedSingleton<IDistributedCache, Unreachable>("answers")
                  .Configure<HybridCacheOptions>(static options => options.DistributedCacheServiceKey = "answers")
        );

        await ( ( await Send(services, new LaunchRocket.Request("Falcon") { Key = "limit-3" }) ).Value as Launch ).Should().NotBeNull();

        await log.Of(LogLevel.Warning).Should().HaveSingleItem();
    }

    [Test]
    public async Task Should_Answer_With_A_Response_That_Is_Too_Large_To_Store()
    {
        var log = new LogLines();
        await using var services = await Services(
            s => s.AddLogging(logging => logging.AddProvider(log)).Configure<HybridCacheOptions>(static options => options.MaximumPayloadBytes = 300)
        );
        var rocket = new string('r', 500);

        var first = await Send(services, new LaunchRocket.Request(rocket) { Key = "limit-1" });
        var retried = await Send(services, new LaunchRocket.Request(rocket) { Key = "limit-1" });

        await ( first.Value as Launch )!.Rocket.Should().BeEqualTo(rocket);
        // The work isn't done twice: the key stays in use.
        await ( retried.Value as Conflict ).Should().NotBeNull();
        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
        var line = await log.Of(LogLevel.Warning).Should().HaveSingleItem();
        await line.Should().Contain(services.GetRequiredService<IIdempotentRequest<LaunchRocket.Request, LaunchRocket.Result>>().Operation);
        await log.All.Should().NotContain("limit-1");
    }

    [Test]
    public async Task Should_Run_A_Request_While_The_Distributed_Cache_Cannot_Be_Reached()
    {
        var log = new LogLines();
        await using var services = await Services(s => s.AddLogging(logging => logging.AddProvider(log)).AddSingleton<IDistributedCache, Unreachable>());

        var first = await Send(services, new LaunchRocket.Request("Falcon") { Key = "limit-2" });

        await ( first.Value as Launch )!.Rocket.Should().BeEqualTo("Falcon");
        var line = await log.Of(LogLevel.Warning).Should().HaveSingleItem();
        await line.Should().Contain("distributed cache");
        await log.All.Should().NotContain("limit-2");

        // What this instance remembers still counts.
        var retried = await Send(services, new LaunchRocket.Request("Falcon") { Key = "limit-2" });
        await ( retried.Value as Launch ).Should().BeEqualTo(first.Value as Launch);
        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
    }

    private sealed class Unreachable : IDistributedCache
    {
        private static Exception Down => new TimeoutException("Nobody is there.");
        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => Task.FromException<byte[]?>(Down);
        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) => Task.FromException(Down);
        public Task RemoveAsync(string key, CancellationToken token = default) => Task.FromException(Down);
        public Task RefreshAsync(string key, CancellationToken token = default) => Task.FromException(Down);
        public byte[]? Get(string key) => throw Down;
        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => throw Down;
        public void Remove(string key) => throw Down;
        public void Refresh(string key) => throw Down;
    }
}
