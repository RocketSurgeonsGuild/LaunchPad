using System.Text;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Foundation;

using static Idempotency.Tests.IdempotencyBehaviorTests;

namespace Idempotency.Tests;

/// <summary>Two requests that arrive at the same moment with one key: the handler runs for one of them.</summary>
public class SimultaneousRequestTests
{
    // Written by an earlier version of the application, whose cases and members were others, or by something else.
    [Test]
    [Arguments("not json")]
    [Arguments("{}")]
    [Arguments("another case")]
    [Arguments("another shape")]
    [Arguments("another rule")]
    public async Task Should_Run_One_Of_Two_Requests_That_Find_An_Entry_They_Cannot_Read(string stored)
    {
        var store = new RecordingStore();
        await using var services = await Services(s => s.AddSingleton<IIdempotencyStore>(new Together(store)));
        var request = new LaunchRocket.Request("Falcon") { Key = "together-1" };
        var idempotent = services.GetRequiredService<IIdempotentRequest<LaunchRocket.Request, LaunchRocket.Result>>();
        var hash = idempotent.Hash(request, services.GetRequiredService<IOptions<JsonSerializerOptions>>().Value);
        var entry = stored switch
        {
            "another case" => IdempotencyEntry.Answered(hash, """{"case":"Idempotency.Tests.Scrubbed","value":{}}"""u8.ToArray()),
            "another shape" => IdempotencyEntry.Answered(hash, """{"case":"Idempotency.Tests.Launch","value":{"id":12}}"""u8.ToArray()),
            // The constructor of what it was doesn't take it any more, and says so with an exception of its own.
            "another rule" => IdempotencyEntry.Answered(hash, """{"case":"Idempotency.Tests.Launch","value":{"id":"0a5bb4b5-5b9c-4b2f-9a53-6c44c0a4e0c1","rocket":""}}"""u8.ToArray()),
            _ => Encoding.UTF8.GetBytes(stored),
        };
        await store.SetAsync($"{idempotent.Operation}:together-1", entry, TimeSpan.FromHours(24));

        await RunsOnce(services, request);
    }

    [Test]
    public async Task Should_Run_One_Of_Two_Requests_That_Both_Find_No_Entry()
    {
        await using var services = await Services(s => s.AddSingleton<IIdempotencyStore>(new Together(new RecordingStore())));

        await RunsOnce(services, new LaunchRocket.Request("Falcon") { Key = "together-2" });
    }

    private static async Task RunsOnce(IServiceProvider services, LaunchRocket.Request request)
    {
        var answers = await Task.WhenAll(Task.Run(() => Send(services, request)), Task.Run(() => Send(services, request)));

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
        await answers.Count(static answer => answer.Value is Launch).Should().BeGreaterThanOrEqualTo(1);
        await answers.All(static answer => answer.Value is Launch or Conflict).Should().BeTrue();
        await answers.Select(static answer => answer.Value).OfType<Launch>().Distinct().Count().Should().BeEqualTo(1);
    }

    // Answers the first two who ask only once both have asked, with what was there before either went on.
    private sealed class Together(RecordingStore store) : IIdempotencyStore
    {
        private readonly TaskCompletionSource _both = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _asked;

        public async ValueTask<ReadOnlyMemory<byte>?> GetAsync(string key, CancellationToken cancellationToken = default)
        {
            var entry = await store.GetAsync(key, cancellationToken);
            var asked = Interlocked.Increment(ref _asked);
            if (asked == 2) _both.SetResult();
            if (asked <= 2) await _both.Task.WaitAsync(TimeSpan.FromSeconds(30), cancellationToken);
            return entry;
        }

        public ValueTask SetAsync(string key, ReadOnlyMemory<byte> entry, TimeSpan expiration, CancellationToken cancellationToken = default) =>
            store.SetAsync(key, entry, expiration, cancellationToken);

        public ValueTask<bool> TryAddAsync(string key, ReadOnlyMemory<byte> entry, TimeSpan expiration, CancellationToken cancellationToken = default) =>
            store.TryAddAsync(key, entry, expiration, cancellationToken);

        public ValueTask<bool> TryReplaceAsync(
            string key,
            ReadOnlyMemory<byte> current,
            ReadOnlyMemory<byte> entry,
            TimeSpan expiration,
            CancellationToken cancellationToken = default
        ) => store.TryReplaceAsync(key, current, entry, expiration, cancellationToken);

        public ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default) => store.RemoveAsync(key, cancellationToken);
    }
}
