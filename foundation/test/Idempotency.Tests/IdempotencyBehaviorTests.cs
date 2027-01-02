using System.Text.Json;
using Joinery.Dovetail;
using Joinery.Dovetail.Joints;
using Keryx;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Idempotency.Tests;

/// <summary>
///     Idempotency keys in the mediator: Foundation's <c>IdempotencyBehavior</c>, which a template calls, answers a request whose key it has seen
///     with the stored response, and the handler does not run again. The host is wired by its joints, as an application's is.
/// </summary>
public class IdempotencyBehaviorTests
{
    internal static async Task<ServiceProvider> Services(Action<IServiceCollection>? configure = null)
    {
        var context = await DovetailContext.FromAsync(Imports.Joints());
        var configuration = new ConfigurationManager();
        await configuration.ApplyConfiguration(context);
        context.Set<IConfiguration>(configuration);

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        await services.ApplyService(context);
        services.AddSingleton<Handled>();
        services.AddSingleton<Gate>().AddSingleton<Plan>();
        services.AddSingleton<Rights>();
        services.AddSingleton<Caller>();
        services.AddJsonTypeInfoResolver(IdempotencyJsonContext.Default);
        configure?.Invoke(services);
        return services.BuildServiceProvider(true);
    }

    internal static Task<TResponse> Send<TResponse>(IServiceProvider services, IRequest<TResponse> request) =>
        Send(services, request, TestContext.Current!.Execution.CancellationToken);

    internal static async Task<TResponse> Send<TResponse>(IServiceProvider services, IRequest<TResponse> request, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request, cancellationToken);
    }

    [Test]
    public async Task Should_Run_The_Handler_Once_For_Two_Requests_With_The_Same_Key()
    {
        await using var services = await Services();

        var first = await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-1") });
        var second = await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-1") });

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
        await ( second.Value as Launch ).Should().BeEqualTo(first.Value as Launch);
    }

    [Test]
    public async Task Should_Replay_An_Error_Case()
    {
        await using var services = await Services();

        var first = await Send(services, new LaunchRocket.Request("missing") { IdempotencyKey = new("launch-2") });
        var second = await Send(services, new LaunchRocket.Request("missing") { IdempotencyKey = new("launch-2") });

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
        await ( first.Value as NotFound ).Should().NotBeNull();
        // A problem's Properties is a dictionary, which a record compares by reference: the replayed case is compared by its detail.
        await ( second.Value as NotFound )!.Detail.Should().BeEqualTo("There is no rocket missing.");
    }

    [Test]
    public async Task Should_Replay_A_Case_Without_A_Value()
    {
        await using var services = await Services();

        var first = await Send(services, new CancelLaunch.Request("Falcon") { IdempotencyKey = new("one") });
        var second = await Send(services, new CancelLaunch.Request("Falcon") { IdempotencyKey = new("one") });

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
        await ( first.Value is NoContent ).Should().BeTrue();
        await ( second.Value is NoContent ).Should().BeTrue();
    }

    // Its own converter writes the request as a string.
    [Test]
    public async Task Should_Tell_Requests_Apart_Whose_JSON_Is_No_Object()
    {
        await using var services = await Services();

        var first = await Send(services, new NameRocket.Request("Falcon") { IdempotencyKey = new("name-1") });
        var second = await Send(services, new NameRocket.Request("Falcon") { IdempotencyKey = new("name-1") });
        var other = await Send(services, new NameRocket.Request("Starship") { IdempotencyKey = new("name-1") });

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
        await ( second.Value as Launch ).Should().BeEqualTo(first.Value as Launch);
        await ( other.Value as UnprocessableEntity ).Should().NotBeNull();
    }

    [Test]
    public async Task Should_Replay_The_Standard_Problem_Of_A_Problem_Case()
    {
        await using var services = await Services();

        await Send(services, new ScrubLaunch.Request("missing") { IdempotencyKey = new("scrub-1") });
        var second = await Send(services, new ScrubLaunch.Request("missing") { IdempotencyKey = new("scrub-1") });

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
        await ( second.Value as NotFound )!.Detail.Should().BeEqualTo("There is no launch of missing.");
    }

    [Test]
    public async Task Should_Run_Every_Request_Without_A_Key_And_Store_Nothing()
    {
        var store = new RecordingStore();
        await using var services = await Services(s => s.AddSingleton<IIdempotencyStore>(store));

        await Send(services, new LaunchRocket.Request("Falcon"));
        await Send(services, new LaunchRocket.Request("Falcon"));

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
        await store.Entries.Count.Should().BeEqualTo(0);
    }

    [Test]
    public async Task Should_Store_Nothing_For_A_Request_That_Fails_Validation()
    {
        await using var services = await Services();

        var invalid = await Send(services, new LaunchRocket.Request("") { IdempotencyKey = new("launch-3") });
        var corrected = await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-3") });

        await ( invalid.Value as UnprocessableEntity ).Should().NotBeNull();
        await ( corrected.Value as Launch )!.Rocket.Should().BeEqualTo("Falcon");
        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Store_Nothing_When_The_Handler_Throws()
    {
        var store = new RecordingStore();
        await using var services = await Services(s => s.AddSingleton<IIdempotencyStore>(store));

        await Assert.That(async () => await Send(services, new LaunchRocket.Request("broken") { IdempotencyKey = new("launch-4") })).Throws<InvalidOperationException>();
        await Assert.That(async () => await Send(services, new LaunchRocket.Request("broken") { IdempotencyKey = new("launch-4") })).Throws<InvalidOperationException>();

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
        await store.Entries.Count.Should().BeEqualTo(0);
    }

    [Test]
    [Arguments(nameof(Unauthorized))]
    [Arguments(nameof(Forbidden))]
    [Arguments(nameof(NotYourRocket))]
    public async Task Should_Not_Store_A_Refusal_Of_The_Handler(string refusal)
    {
        var store = new RecordingStore();
        await using var services = await Services(s => s.AddSingleton<IIdempotencyStore>(store));
        var request = new BoardRocket.Request(refusal) { IdempotencyKey = new("board-1") };

        await ( await Send(services, request) ).Value!.GetType().Name.Should().BeEqualTo(refusal);
        await store.Entries.Count.Should().BeEqualTo(0);

        // Given the right, the same caller sends the same request with the same key, whose answer is stored then.
        services.GetRequiredService<Rights>().Given = true;
        var launched = await Send(services, request);
        await ( launched.Value as Launch ).Should().NotBeNull();
        services.GetRequiredService<Rights>().Given = false;
        await ( ( await Send(services, request) ).Value as Launch ).Should().BeEqualTo(launched.Value as Launch);
        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
    }

    [Test]
    [Arguments(nameof(Unauthorized))]
    [Arguments(nameof(Forbidden))]
    public async Task Should_Not_Store_A_Refusal_In_A_Problem_Case(string refusal)
    {
        var store = new RecordingStore();
        await using var services = await Services(s => s.AddSingleton<IIdempotencyStore>(store));

        await ( await Send(services, new ScrubRocket.Request(refusal) { IdempotencyKey = new("scrub-3") }) ).Value!.GetType().Name.Should().BeEqualTo(refusal);
        await store.Entries.Count.Should().BeEqualTo(0);
        services.GetRequiredService<Rights>().Given = true;
        await ( ( await Send(services, new ScrubRocket.Request(refusal) { IdempotencyKey = new("scrub-3") }) ).Value as Launch ).Should().NotBeNull();
    }

    // What an earlier version of LaunchPad stored is still in the application's store for a day.
    [Test]
    public async Task Should_Run_A_Request_Whose_Refusal_Was_Stored_Before()
    {
        var store = new RecordingStore();
        await using var services = await Services(s => s.AddSingleton<IIdempotencyStore>(store));
        var json = services.GetRequiredService<IOptions<JsonSerializerOptions>>().Value;
        var idempotent = services.GetRequiredService<IIdempotentRequest<BoardRocket.Request, BoardRocket.Result>>();
        var request = new BoardRocket.Request(nameof(Forbidden)) { IdempotencyKey = new("board-2") };
        store.Put(
            $"{idempotent.Operation}:board-2",
            IdempotencyEntry.Answered(idempotent.Hash(request, json), IdempotentResponse.Write(typeof(Forbidden).FullName!, new Forbidden("Not you."), json))
        );

        services.GetRequiredService<Rights>().Given = true;
        await ( ( await Send(services, request) ).Value as Launch ).Should().NotBeNull();
        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Keep_The_Keys_Of_Different_Operations_Apart()
    {
        await using var services = await Services();

        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("shared") });
        var scrubbed = await Send(services, new ScrubLaunch.Request("Falcon") { IdempotencyKey = new("shared") });

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
        await ( scrubbed.Value as Launch ).Should().NotBeNull();
    }

    [Test]
    public async Task Should_Use_The_Applications_Own_Store_And_Keep_Entries_A_Day()
    {
        var store = new RecordingStore();
        await using var services = await Services(s => s.AddSingleton<IIdempotencyStore>(store));

        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-5") });
        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-5") });

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
        await store.Entries.Values.Select(e => e.Expiration).Should().BeEquivalentTo([TimeSpan.FromHours(24),]);
    }

    [Test]
    public async Task Should_Keep_Entries_As_Long_As_The_Application_Says()
    {
        var store = new RecordingStore();
        await using var services = await Services(
            s => s.AddSingleton<IIdempotencyStore>(store).Configure<IdempotencyOptions>(options => options.Expiration = TimeSpan.FromMinutes(5))
        );

        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-6") });

        await store.Entries.Values.Select(e => e.Expiration).Should().BeEquivalentTo([TimeSpan.FromMinutes(5),]);
    }

    [Test]
    public async Task Should_Answer_Unprocessable_Entity_To_A_Key_Reused_With_A_Different_Request()
    {
        await using var services = await Services();

        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-7") });
        var reused = await Send(services, new LaunchRocket.Request("Starship") { IdempotencyKey = new("launch-7") });

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
        await ( reused.Value as UnprocessableEntity ).Should().NotBeNull();
    }

    [Test]
    public async Task Should_Answer_The_Problem_Case_To_A_Key_Reused_With_A_Different_Request()
    {
        await using var services = await Services();

        await Send(services, new ScrubLaunch.Request("Falcon") { IdempotencyKey = new("scrub-2") });
        var reused = await Send(services, new ScrubLaunch.Request("Starship") { IdempotencyKey = new("scrub-2") });

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
        await ( reused.Value as UnprocessableEntity ).Should().NotBeNull();
    }

    [Test]
    public async Task Should_Compare_Requests_Without_Their_Key()
    {
        await using var services = await Services();
        var idempotent = services.GetRequiredService<IIdempotentRequest<LaunchRocket.Request, LaunchRocket.Result>>();
        var json = services.GetRequiredService<IOptions<JsonSerializerOptions>>().Value;

        var first = idempotent.Hash(new LaunchRocket.Request("Falcon") { IdempotencyKey = new("one") }, json);
        var second = idempotent.Hash(new LaunchRocket.Request("Falcon") { IdempotencyKey = new("two") }, json);
        var other = idempotent.Hash(new LaunchRocket.Request("Starship") { IdempotencyKey = new("one") }, json);

        await second.Should().BeEqualTo(first);
        await other.Should().NotBeEqualTo(first);
    }

    [Test]
    public async Task Should_Answer_Conflict_While_The_First_Request_With_The_Key_Runs_And_Replay_It_After()
    {
        await using var services = await Services();
        var gate = services.GetRequiredService<Gate>();

        var first = Send(services, new HoldLaunch.Request("Falcon") { IdempotencyKey = new("hold-1") });
        await gate.Entered.Task;
        var during = await Send(services, new HoldLaunch.Request("Falcon") { IdempotencyKey = new("hold-1") });
        gate.Released.SetResult();
        var finished = await first;
        var after = await Send(services, new HoldLaunch.Request("Falcon") { IdempotencyKey = new("hold-1") });

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
        await ( during.Value as Conflict ).Should().NotBeNull();
        await ( after.Value as Launch ).Should().BeEqualTo(finished.Value as Launch);
    }

    [Test]
    public async Task Should_Run_The_Handler_Once_For_Many_Requests_That_Begin_At_Once()
    {
        await using var services = await Services();

        var answers = await Task.WhenAll(Enumerable.Range(0, 50).Select(_ => Task.Run(() => Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-10") }))));

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
        await answers.All(answer => answer.Value is Launch or Conflict).Should().BeTrue();
    }

    // Another request with the key began after this one had looked for an entry.
    [Test]
    [Arguments("answered", nameof(Launch))]
    [Arguments("running", nameof(Conflict))]
    [Arguments("released", nameof(Conflict))]
    public async Task Should_Not_Run_A_Request_When_Another_With_The_Key_Began_In_Between(string other, string answer)
    {
        var store = new RecordingStore();
        await using var services = await Services(s => s.AddSingleton<IIdempotencyStore>(new Overtaken(store)));
        var json = services.GetRequiredService<IOptions<JsonSerializerOptions>>().Value;
        var idempotent = services.GetRequiredService<IIdempotentRequest<LaunchRocket.Request, LaunchRocket.Result>>();
        var request = new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-11") };
        var hash = idempotent.Hash(request, json);
        var entry = other switch
        {
            "answered" => IdempotencyEntry.Answered(hash, idempotent.Write(new Launch(Guid.NewGuid(), "Falcon"), json)!),
            "running" => IdempotencyEntry.Running(hash),
            _ => null,
        };
        if (entry is { }) store.Put($"{idempotent.Operation}:launch-11", entry);

        await ( await Send(services, request) ).Value!.GetType().Name.Should().BeEqualTo(answer);
        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(0);
    }

    [Test]
    [Arguments("not json")]
    [Arguments("{}")]
    public async Task Should_Run_A_Request_Whose_Entry_It_Cannot_Read(string entry)
    {
        var store = new RecordingStore();
        await using var services = await Services(s => s.AddSingleton<IIdempotencyStore>(store));
        var operation = services.GetRequiredService<IIdempotentRequest<LaunchRocket.Request, LaunchRocket.Result>>().Operation;
        store.Put($"{operation}:launch-12", System.Text.Encoding.UTF8.GetBytes(entry));

        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-12") });
        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-12") });

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Release_The_Key_Of_A_Request_That_Throws()
    {
        await using var services = await Services();

        await Assert.That(async () => await Send(services, new LaunchRocket.Request("broken") { IdempotencyKey = new("launch-9") })).Throws<InvalidOperationException>();
        await Assert.That(async () => await Send(services, new LaunchRocket.Request("broken") { IdempotencyKey = new("launch-9") })).Throws<InvalidOperationException>();

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
    }

    [Test]
    public async Task Should_Scope_Keys_With_The_Applications_Own_Scope()
    {
        var scope = new SwitchableScope();
        await using var services = await Services(s => s.AddSingleton<IIdempotencyScope>(scope));

        scope.Caller = "tenant-1";
        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-7") });
        scope.Caller = "tenant-2";
        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-7") });
        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-7") });

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
    }

    [Test]
    public async Task Should_Scope_Keys_To_The_Operation_Alone_Without_A_Scope()
    {
        await using var services = await Services();

        await services.GetRequiredService<IIdempotencyScope>().Should().BeSameReferenceAs(IdempotencyBehavior.NoScope);
        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-8") });
        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-8") });

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Store_The_Answer_When_The_Caller_Goes_Away_While_The_Handler_Finishes()
    {
        var store = new RecordingStore { HonoursCancellation = true, };
        await using var services = await Services(s => s.AddSingleton<IIdempotencyStore>(store));
        var caller = services.GetRequiredService<Caller>();

        AbandonLaunch.Result first;
        await using (var scope = services.CreateAsyncScope())
        {
            first = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new AbandonLaunch.Request("Falcon") { IdempotencyKey = new("abandon-1") }, caller.Token);
        }

        caller.Return();
        var retried = await Send(services, new AbandonLaunch.Request("Falcon") { IdempotencyKey = new("abandon-1") });

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
        await ( retried.Value as Launch ).Should().BeEqualTo(first.Value as Launch);
    }

    private sealed class SwitchableScope : IIdempotencyScope
    {
        public string? Caller { get; set; }
        public IdempotencyCaller GetCaller() => IdempotencyCaller.Named(Caller);
    }

    // Has no entry for the first who asks, and doesn't let it add one.
    private sealed class Overtaken(RecordingStore store) : IIdempotencyStore
    {
        private bool _asked;

        public ValueTask<ReadOnlyMemory<byte>?> GetAsync(string key, CancellationToken cancellationToken = default)
        {
            if (_asked) return store.GetAsync(key, cancellationToken);
            _asked = true;
            return ValueTask.FromResult<ReadOnlyMemory<byte>?>(null);
        }

        public ValueTask<bool> TryAddAsync(string key, ReadOnlyMemory<byte> entry, TimeSpan expiration, CancellationToken cancellationToken = default) => ValueTask.FromResult(false);

        public ValueTask<bool> TryReplaceAsync(
            string key,
            ReadOnlyMemory<byte> current,
            ReadOnlyMemory<byte> entry,
            TimeSpan expiration,
            CancellationToken cancellationToken = default
        ) => ValueTask.FromResult(false);

        public ValueTask<bool> TryRemoveAsync(string key, ReadOnlyMemory<byte> current, CancellationToken cancellationToken = default) => store.TryRemoveAsync(key, current, cancellationToken);
    }
}
