using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Idempotency.Tests;

/// <summary>The store a host gets that references HybridCache and registers none of its own.</summary>
public class HybridCacheIdempotencyStoreTests
{
    private static readonly TimeSpan _day = TimeSpan.FromHours(24);

    private static ServiceProvider Services()
    {
        var services = new ServiceCollection();
        services.AddHybridCache();
        services.AddSingleton<IIdempotencyStore, HybridCacheIdempotencyStore>();
        return services.BuildServiceProvider(true);
    }

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    // An empty entry is one the behavior can't read and replaces, without asking whether another request has begun.
    [Test]
    public async Task Should_Have_No_Entry_For_A_Key_It_Was_Not_Given()
    {
        await using var services = Services();
        var store = services.GetRequiredService<IIdempotencyStore>();

        await ( await store.GetAsync("one", Cancellation) ).HasValue.Should().BeFalse();
        // Reading it stored nothing either.
        await ( await store.TryAddAsync("one", "running"u8.ToArray(), _day, Cancellation) ).Should().BeTrue();
    }

    [Test]
    public async Task Should_Add_An_Entry_Once_Until_It_Is_Removed()
    {
        await using var services = Services();
        var store = services.GetRequiredService<IIdempotencyStore>();

        await ( await store.TryAddAsync("one", "first"u8.ToArray(), _day, Cancellation) ).Should().BeTrue();
        await ( await store.TryAddAsync("one", "second"u8.ToArray(), _day, Cancellation) ).Should().BeFalse();
        await Text(await store.GetAsync("one", Cancellation)).Should().BeEqualTo("first");

        await store.SetAsync("one", "answered"u8.ToArray(), _day, Cancellation);
        await Text(await store.GetAsync("one", Cancellation)).Should().BeEqualTo("answered");

        await store.RemoveAsync("one", Cancellation);
        await ( await store.GetAsync("one", Cancellation) ).HasValue.Should().BeFalse();
        await ( await store.TryAddAsync("one", "third"u8.ToArray(), _day, Cancellation) ).Should().BeTrue();
    }

    [Test]
    public async Task Should_Add_An_Entry_For_One_Of_Many_Requests_That_Begin_At_Once()
    {
        await using var services = Services();
        var store = services.GetRequiredService<IIdempotencyStore>();

        var added = await Task.WhenAll(
            Enumerable.Range(0, 50).Select(number => Task.Run(async () => await store.TryAddAsync("one", new[] { (byte)number }, _day, Cancellation), Cancellation))
        );

        await added.Count(one => one).Should().BeEqualTo(1);
    }

    // A caller that goes away while its key is added: the behavior is told that it was canceled, and has nothing to release.
    [Test]
    public async Task Should_Not_Keep_An_Entry_It_Did_Not_Say_It_Added()
    {
        await using var services = Services();
        var store = services.GetRequiredService<IIdempotencyStore>();

        var kept = 0;
        for (var number = 0; number < 5000; number++)
        {
            using var caller = new CancellationTokenSource();
            var leaves = Task.Run(caller.Cancel, Cancellation);
            try
            {
                await store.TryAddAsync($"{number}", "running"u8.ToArray(), _day, caller.Token);
            }
            catch (OperationCanceledException)
            {
                if (( await store.GetAsync($"{number}", Cancellation) ).HasValue) kept++;
            }

            await leaves;
        }

        await kept.Should().BeEqualTo(0);
    }

    private static string? Text(ReadOnlyMemory<byte>? entry) => entry is { } bytes ? Encoding.UTF8.GetString(bytes.Span) : null;
}
