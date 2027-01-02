using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using Rocket.Surgery.LaunchPad.Foundation;

using static Idempotency.Tests.IdempotencyBehaviorTests;

namespace Idempotency.Tests;

/// <summary>
///     How long a key is in use while nobody answers its request, and what becomes of the request where the store fails: the caller gets what the
///     handler did, and the log says the rest.
/// </summary>
public class InUseTests
{
    private static readonly TimeSpan _inUse = TimeSpan.FromMinutes(5);

    // A process that was killed leaves its key in use: nobody stores an answer or releases it.
    [Test]
    public async Task Should_Run_A_Request_Again_Once_The_Key_Of_A_Killed_Process_Is_No_Longer_In_Use()
    {
        var time = new FakeTimeProvider();
        var store = new RecordingStore { Time = time };
        await using var killed = await Services(s => s.AddSingleton<TimeProvider>(time).AddSingleton<IIdempotencyStore>(store));
        await using var services = await Services(s => s.AddSingleton<TimeProvider>(time).AddSingleton<IIdempotencyStore>(store));
        services.GetRequiredService<Gate>().Released.SetResult();
        var request = new HoldLaunch.Request("Falcon") { IdempotencyKey = new("killed-1") };
        // Its handler never gets any further.
        _ = Send(killed, request, CancellationToken.None);
        await killed.GetRequiredService<Gate>().Entered.Task;

        time.Advance(_inUse - TimeSpan.FromSeconds(1));
        await ( ( await Send(services, request) ).Value as Conflict ).Should().NotBeNull();
        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(0);

        time.Advance(TimeSpan.FromSeconds(1));
        var launched = await Send(services, request);
        await ( launched.Value as Launch ).Should().NotBeNull();
        await ( ( await Send(services, request) ).Value as Launch ).Should().BeEqualTo(launched.Value as Launch);
        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Keep_A_Key_In_Use_As_Long_As_The_Application_Says()
    {
        var store = new RecordingStore();
        await using var services = await Services(
            s => s.AddSingleton<IIdempotencyStore>(store)
                  .Configure<IdempotencyOptions>(
                       static options =>
                       {
                           options.InUseExpiration = TimeSpan.FromSeconds(30);
                           options.Expiration = TimeSpan.FromHours(2);
                       }
                   )
        );

        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("times-1") });

        await string.Join(' ', store.Expirations).Should().BeEqualTo("00:00:30 02:00:00");
    }

    [Test]
    [MatrixDataSource]
    public async Task Should_Refuse_A_Time_That_Makes_No_Sense(
        [Matrix(nameof(IdempotencyOptions.Expiration), nameof(IdempotencyOptions.InUseExpiration))] string option,
        [Matrix(0, -1, 3651)] int days
    )
    {
        await using var services = await Services(
            s => s.Configure<IdempotencyOptions>(
                options =>
                {
                    if (option == nameof(IdempotencyOptions.Expiration)) options.Expiration = TimeSpan.FromDays(days);
                    else options.InUseExpiration = TimeSpan.FromDays(days);
                }
            )
        );

        // What a host asks when it starts.
        var refused = await Assert.That(async () => await services.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(TestContext.Current!.Execution.CancellationToken)).Throws<OptionsValidationException>();

        await refused!.Failures.Should().BeEquivalentTo([$"IdempotencyOptions.{option} must be greater than 0 and 3650 days at most."]);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Answer_The_Caller_Of_A_Handler_That_Takes_Longer_And_Warn(bool fails)
    {
        var time = new FakeTimeProvider();
        var log = new LogLines();
        var store = new RecordingStore { Time = time };
        await using var services = await Services(
            s => s.AddSingleton<TimeProvider>(time).AddSingleton<IIdempotencyStore>(store).AddLogging(logging => logging.AddProvider(log))
        );
        var gate = services.GetRequiredService<Gate>();
        using var caller = new CancellationTokenSource();
        var request = new HoldLaunch.Request("Falcon") { IdempotencyKey = new("long-1") };

        var first = Send(services, request, caller.Token);
        await gate.Entered.Task;
        time.Advance(_inUse);
        // Sent again, it runs beside the first, and the key is its own now.
        var second = Send(services, request);
        await services.GetRequiredService<Handled>().Until(2);

        if (fails)
        {
            await caller.CancelAsync();
            await Assert.That(async () => await first).Throws<OperationCanceledException>();
            await store.Entries.Count.Should().BeEqualTo(1);
            gate.Released.SetResult();
        }
        else
        {
            gate.Released.SetResult();
            await ( ( await first ).Value as Launch ).Should().NotBeNull();
        }

        await ( ( await second ).Value as Launch ).Should().NotBeNull();
        var line = await log.Of(LogLevel.Warning).Should().HaveSingleItem();
        await line.Should().StartWith(Operation(services));
        await line.Should().Contain("00:05:00");
        await log.All.Should().NotContain("long-1");
    }

    // The handler of the retry finds the work done and fails, or says something else. That must not undo what the first left.
    [Test]
    [Arguments("breaks")]
    [Arguments("refuses")]
    [Arguments("is missing")]
    [Arguments("launches")]
    public async Task Should_Keep_The_Answer_Of_A_Handler_That_Took_Longer_Whatever_Becomes_Of_The_Retry(string retry)
    {
        var time = new FakeTimeProvider();
        await using var services = await Services(s => s.AddSingleton<TimeProvider>(time).AddSingleton<IIdempotencyStore>(new RecordingStore { Time = time }));
        var (plan, handled) = (services.GetRequiredService<Plan>(), services.GetRequiredService<Handled>());
        var request = new PlanLaunch.Request("Falcon") { IdempotencyKey = new("overlap-1") };

        var first = Send(services, request);
        await handled.Until(1);
        time.Advance(_inUse);
        var second = Send(services, request);
        await handled.Until(2);
        plan.Of(0).SetResult("launches");
        var launched = ( await first ).Value as Launch;
        await launched.Should().NotBeNull();
        plan.Of(1).SetResult(retry);
        if (retry == "breaks") await Assert.That(async () => await second).Throws<InvalidOperationException>();
        else await second;

        await ( ( await Send(services, request) ).Value as Launch ).Should().BeEqualTo(launched);
        await handled.Count.Should().BeEqualTo(2);
    }

    [Test]
    [Arguments("breaks")]
    [Arguments("is missing")]
    [Arguments("launches")]
    public async Task Should_Keep_The_Answer_Of_A_Retry_That_Was_Faster(string slow)
    {
        var time = new FakeTimeProvider();
        await using var services = await Services(s => s.AddSingleton<TimeProvider>(time).AddSingleton<IIdempotencyStore>(new RecordingStore { Time = time }));
        var (plan, handled) = (services.GetRequiredService<Plan>(), services.GetRequiredService<Handled>());
        var request = new PlanLaunch.Request("Falcon") { IdempotencyKey = new("overlap-2") };

        var first = Send(services, request);
        await handled.Until(1);
        time.Advance(_inUse);
        plan.Of(1).SetResult("launches");
        var launched = ( await Send(services, request) ).Value as Launch;
        await launched.Should().NotBeNull();
        plan.Of(0).SetResult(slow);
        if (slow == "breaks") await Assert.That(async () => await first).Throws<InvalidOperationException>();
        else await first;

        await ( ( await Send(services, request) ).Value as Launch ).Should().BeEqualTo(launched);
        await handled.Count.Should().BeEqualTo(2);
    }

    // Nobody sent it again meanwhile, so nothing is there any more.
    [Test]
    public async Task Should_Store_The_Answer_Of_A_Handler_That_Took_Longer()
    {
        var time = new FakeTimeProvider();
        await using var services = await Services(s => s.AddSingleton<TimeProvider>(time).AddSingleton<IIdempotencyStore>(new RecordingStore { Time = time }));
        var (plan, handled) = (services.GetRequiredService<Plan>(), services.GetRequiredService<Handled>());
        var request = new PlanLaunch.Request("Falcon") { IdempotencyKey = new("overlap-3") };

        var first = Send(services, request);
        await handled.Until(1);
        time.Advance(_inUse);
        plan.Of(0).SetResult("launches");

        await ( ( await first ).Value as Launch ).Should().BeEqualTo(( await Send(services, request) ).Value as Launch);
        await handled.Count.Should().BeEqualTo(1);
    }

    // Another request takes the key, or lets it go, between two calls of the store.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Store_The_Answer_Although_The_Key_Changes_While_It_Is_Stored(bool begins)
    {
        var time = new FakeTimeProvider();
        var store = new RecordingStore { Time = time };
        await using var services = await Services(s => s.AddSingleton<TimeProvider>(time).AddSingleton<IIdempotencyStore>(store));
        var (plan, handled) = (services.GetRequiredService<Plan>(), services.GetRequiredService<Handled>());
        var request = new PlanLaunch.Request("Falcon") { IdempotencyKey = new("overlap-4") };

        var first = Send(services, request);
        await handled.Until(1);
        var (key, stored) = store.Entries.Single();
        var hash = IdempotencyEntry.Open(stored.Entry).Hash!;
        time.Advance(_inUse);
        if (!begins) store.Put(key, IdempotencyEntry.Running(hash));
        store.AfterGet = () =>
        {
            store.AfterGet = null;
            if (begins) store.Put(key, IdempotencyEntry.Running(hash));
            else store.Clear();
        };
        plan.Of(0).SetResult("launches");
        var launched = ( await first ).Value as Launch;

        await ( ( await Send(services, request) ).Value as Launch ).Should().BeEqualTo(launched);
        await handled.Count.Should().BeEqualTo(1);
    }

    // Each time it looks, the same request was sent once more. It gives up, and its caller has the answer all the same.
    [Test]
    public async Task Should_Try_Five_Times_To_Store_An_Answer()
    {
        var log = new LogLines();
        var time = new FakeTimeProvider();
        var store = new RecordingStore { Time = time };
        await using var services = await Services(s => s.AddSingleton<TimeProvider>(time).AddSingleton<IIdempotencyStore>(store).AddLogging(logging => logging.AddProvider(log)));
        var request = new PlanLaunch.Request("Falcon") { IdempotencyKey = new("overlap-6") };

        var first = Send(services, request);
        await services.GetRequiredService<Handled>().Until(1);
        var (key, stored) = store.Entries.Single();
        var hash = IdempotencyEntry.Open(stored.Entry).Hash!;
        store.Put(key, IdempotencyEntry.Running(hash));
        store.AfterGet = () => store.Put(key, IdempotencyEntry.Running(hash));
        var asked = store.Asked;
        services.GetRequiredService<Plan>().Of(0).SetResult("launches");

        await ( ( await first ).Value as Launch )!.Rocket.Should().BeEqualTo("Falcon");
        await ( store.Asked - asked ).Should().BeEqualTo(5);
        // The entry is that of the request sent last, which still runs.
        await IdempotencyEntry.Open(store.Entries[key].Entry).Response.HasValue.Should().BeFalse();
        await ( await log.Of(LogLevel.Warning).Should().HaveSingleItem() ).Should().Contain("another request had taken it");
    }

    // The key is the other request's by then, whose caller may have its answer already.
    [Test]
    public async Task Should_Say_So_When_A_Different_Request_Took_The_Key_Of_A_Handler_That_Took_Longer()
    {
        var log = new LogLines();
        var time = new FakeTimeProvider();
        await using var services = await Services(
            s => s.AddSingleton<TimeProvider>(time).AddSingleton<IIdempotencyStore>(new RecordingStore { Time = time }).AddLogging(logging => logging.AddProvider(log))
        );
        var (plan, handled) = (services.GetRequiredService<Plan>(), services.GetRequiredService<Handled>());

        var first = Send(services, new PlanLaunch.Request("Falcon") { IdempotencyKey = new("overlap-5") });
        await handled.Until(1);
        time.Advance(_inUse);
        plan.Of(1).SetResult("launches");
        var other = ( await Send(services, new PlanLaunch.Request("Starship") { IdempotencyKey = new("overlap-5") }) ).Value as Launch;
        plan.Of(0).SetResult("launches");

        await ( ( await first ).Value as Launch )!.Rocket.Should().BeEqualTo("Falcon");
        await ( ( await Send(services, new PlanLaunch.Request("Starship") { IdempotencyKey = new("overlap-5") }) ).Value as Launch ).Should().BeEqualTo(other);
        await ( ( await Send(services, new PlanLaunch.Request("Falcon") { IdempotencyKey = new("overlap-5") }) ).Value as UnprocessableEntity ).Should().NotBeNull();
        await log.Of(LogLevel.Warning).Should().Contain(line => line.Contains("another request", StringComparison.Ordinal));
        await log.All.Should().NotContain("overlap-5");
    }

    // A database that commits and then doesn't answer in time, for example.
    [Test]
    public async Task Should_Release_A_Key_The_Store_Failed_To_Say_It_Added()
    {
        var store = new RecordingStore { FailureAfterAdding = new TimeoutException("The database took too long.") };
        await using var services = await Services(s => s.AddSingleton<IIdempotencyStore>(store));
        var request = new LaunchRocket.Request("Falcon") { IdempotencyKey = new("failing-4") };

        await Assert.That(async () => await Send(services, request)).Throws<TimeoutException>();
        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(0);
        store.FailureAfterAdding = null;

        await ( ( await Send(services, request) ).Value as Launch ).Should().NotBeNull();
    }

    [Test]
    public async Task Should_Say_That_A_Handler_Took_Longer_Whose_Response_Cannot_Be_Written()
    {
        var log = new LogLines();
        var time = new FakeTimeProvider();
        await using var services = await Services(
            s => s.AddSingleton<TimeProvider>(time).AddSingleton<IIdempotencyStore>(new RecordingStore { Time = time }).AddLogging(logging => logging.AddProvider(log))
        );

        var first = Send(services, new PlanLaunch.Request("Falcon") { IdempotencyKey = new("never-2") });
        await services.GetRequiredService<Handled>().Until(1);
        time.Advance(_inUse);
        services.GetRequiredService<Plan>().Of(0).SetResult("never");
        await first;

        await log.Of(LogLevel.Warning).Length.Should().BeEqualTo(2);
        await log.Of(LogLevel.Warning).Should().Contain(line => line.Contains("00:05:00", StringComparison.Ordinal));
    }

    [Test]
    public async Task Should_Answer_The_Caller_When_The_Response_Cannot_Be_Written()
    {
        var log = new LogLines();
        await using var services = await Services(s => s.AddLogging(logging => logging.AddProvider(log)));
        services.GetRequiredService<Plan>().Of(0).SetResult("never");
        var request = new PlanLaunch.Request("Falcon") { IdempotencyKey = new("never-1") };

        await ( ( await Send(services, request) ).Value as Countdown )!.Seconds.Should().BeEqualTo(double.PositiveInfinity);

        // The work was done, so it isn't done again while the key is in use.
        await ( ( await Send(services, request) ).Value as Conflict ).Should().NotBeNull();
        await ( await log.Of(LogLevel.Warning).Should().HaveSingleItem() ).Should().Contain("could not be stored");
    }

    [Test]
    public async Task Should_Answer_The_Caller_When_The_Response_Cannot_Be_Stored()
    {
        var log = new LogLines();
        var store = new RecordingStore { Failure = new TimeoutException("The database is gone.") };
        await using var services = await Services(s => s.AddSingleton<IIdempotencyStore>(store).AddLogging(logging => logging.AddProvider(log)));

        var answer = await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("failing-1") });

        await ( answer.Value as Launch ).Should().NotBeNull();
        await ( await log.Of(LogLevel.Warning).Should().HaveSingleItem() ).Should().Contain(Launching(services));
        await log.All.Should().NotContain("failing-1");
    }

    [Test]
    public async Task Should_Throw_The_Exception_Of_The_Handler_When_The_Key_Cannot_Be_Released()
    {
        var log = new LogLines();
        var store = new RecordingStore { Failure = new TimeoutException("The database is gone.") };
        await using var services = await Services(s => s.AddSingleton<IIdempotencyStore>(store).AddLogging(logging => logging.AddProvider(log)));

        await Assert.That(async () => await Send(services, new LaunchRocket.Request("broken") { IdempotencyKey = new("failing-2") })).Throws<InvalidOperationException>().WithMessage("The rocket broke.");

        await ( await log.Of(LogLevel.Warning).Should().HaveSingleItem() ).Should().Contain(Launching(services));
        await log.All.Should().NotContain("failing-2");
    }

    [Test]
    public async Task Should_Answer_A_Refusal_When_The_Key_Cannot_Be_Released()
    {
        var log = new LogLines();
        var store = new RecordingStore { Failure = new TimeoutException("The database is gone.") };
        await using var services = await Services(s => s.AddSingleton<IIdempotencyStore>(store).AddLogging(logging => logging.AddProvider(log)));

        var answer = await Send(services, new BoardRocket.Request(nameof(Forbidden)) { IdempotencyKey = new("failing-3") });

        await ( answer.Value as Forbidden ).Should().NotBeNull();
        await ( await log.Of(LogLevel.Warning).Should().HaveSingleItem() ).Should().Contain("could not be released");
    }

    [Test]
    public async Task Should_Run_A_Request_Again_Whose_Caller_Went_Away_While_The_Handler_Ran()
    {
        await using var services = await Services();
        var gate = services.GetRequiredService<Gate>();
        using var caller = new CancellationTokenSource();
        var request = new HoldLaunch.Request("Falcon") { IdempotencyKey = new("gone-1") };

        var first = Send(services, request, caller.Token);
        await gate.Entered.Task;
        await caller.CancelAsync();
        await Assert.That(async () => await first).Throws<OperationCanceledException>();
        gate.Released.SetResult();

        await ( ( await Send(services, request) ).Value as Launch ).Should().NotBeNull();
        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
    }

    // The same with the store an application gets by itself, for both kinds of refusal.
    [Test]
    [Arguments(nameof(Unauthorized))]
    [Arguments(nameof(Forbidden))]
    public async Task Should_Run_A_Request_Again_Whose_Answer_Is_Not_Stored(string refusal)
    {
        await using var services = await Services();
        var request = new BoardRocket.Request(refusal) { IdempotencyKey = new("refused-1") };

        await Send(services, request);
        services.GetRequiredService<Rights>().Given = true;

        await ( ( await Send(services, request) ).Value as Launch ).Should().NotBeNull();
        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
    }

    [Test]
    public async Task Should_Keep_An_Entry_In_The_Distributed_Cache_And_In_Memory_For_The_Same_Time()
    {
        var cache = new RecordingCache();
        await using var services = await Services(s => s.AddSingleton<IDistributedCache>(cache));

        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("cache-1") });

        await cache.Written.Should().BeEquivalentTo([TimeSpan.FromMinutes(5), TimeSpan.FromHours(24)], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Log_A_Replayed_Answer_And_A_Key_In_Use_Without_The_Key()
    {
        var log = new LogLines();
        await using var services = await Services(s => s.AddLogging(logging => logging.AddProvider(log)));
        var gate = services.GetRequiredService<Gate>();
        var request = new HoldLaunch.Request("Falcon") { IdempotencyKey = new("seen-1") };

        var first = Send(services, request);
        await gate.Entered.Task;
        await Send(services, request);
        await ( await log.Of(LogLevel.Information).Should().HaveSingleItem() ).Should().StartWith($"{Operation(services)} did not run");

        gate.Released.SetResult();
        await first;
        await log.Of(LogLevel.Information).Length.Should().BeEqualTo(1);
        await Send(services, request);
        await log.Of(LogLevel.Information)[^1].Should().StartWith($"{Operation(services)} was answered with the response stored");
        await log.All.Should().NotContain("seen-1");
    }

    private static string Operation(IServiceProvider services) => services.GetRequiredService<IIdempotentRequest<HoldLaunch.Request, HoldLaunch.Result>>().Operation;

    private static string Launching(IServiceProvider services) => services.GetRequiredService<IIdempotentRequest<LaunchRocket.Request, LaunchRocket.Result>>().Operation;

    // Has what it was given last, and records how long what it is given is to be kept, to the minute.
    private sealed class RecordingCache : IDistributedCache
    {
        private byte[]? _last;

        public List<TimeSpan> Written { get; } = [];

        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) =>
            Task.FromResult(key.Contains("launchpad-idempotency:", StringComparison.Ordinal) ? _last : null);

        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
        {
            var time = options.AbsoluteExpirationRelativeToNow ?? options.AbsoluteExpiration!.Value - DateTimeOffset.UtcNow;
            Written.Add(TimeSpan.FromMinutes(Math.Round(time.TotalMinutes)));
            _last = value;
            return Task.CompletedTask;
        }

        public Task RemoveAsync(string key, CancellationToken token = default) => Task.CompletedTask;
        public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;
        public byte[]? Get(string key) => throw new NotSupportedException();
        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => throw new NotSupportedException();
        public void Remove(string key) => throw new NotSupportedException();
        public void Refresh(string key) => throw new NotSupportedException();
    }
}
