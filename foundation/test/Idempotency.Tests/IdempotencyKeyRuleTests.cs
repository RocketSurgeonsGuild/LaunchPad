using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Rocket.Surgery.LaunchPad.Foundation;

using static Idempotency.Tests.IdempotencyBehaviorTests;

namespace Idempotency.Tests;

/// <summary>Which keys are taken, and that one that is taken works whatever is stored beside it.</summary>
public class IdempotencyKeyRuleTests
{
    public static IEnumerable<Func<string>> Refused() =>
    [
        static () => new('k', 256),
        static () => "launch\n1",
        static () => "launch\0",
        static () => "\u007f",
        // White space around a key is not part of it, a line break included.
        static () => "launch\u0085!",
        static () => "launch\ud83d",
        static () => "\ud83d\ude80\n!",
    ];

    [Test]
    [MethodDataSource(nameof(Refused))]
    public async Task Should_Refuse_A_Key_That_Is_Too_Long_Or_Has_Control_Characters(string key)
    {
        var store = new RecordingStore();
        await using var services = await Services(s => s.AddSingleton<IIdempotencyStore>(store));

        var refused = await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new(key) });
        var problem = await Send(services, new ScrubLaunch.Request("Falcon") { IdempotencyKey = new(key) });

        await ( refused.Value as UnprocessableEntity )!.Detail.Should().Contain("idempotency key");
        await ( problem.Value as UnprocessableEntity )!.Detail.Should().BeEqualTo(( refused.Value as UnprocessableEntity )!.Detail);
        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(0);
        await store.Entries.Count.Should().BeEqualTo(0);
    }

    // A character outside of the basic plane is two in a string, and neither is one by itself.
    [Test]
    [Arguments("\ud83d\ude80")]
    [Arguments("launch \ud83d\ude80\ud83d\ude80 1")]
    public async Task Should_Take_A_Key_With_Any_Other_Character(string key)
    {
        var store = new RecordingStore();
        await using var services = await Services(s => s.AddSingleton<IIdempotencyStore>(store));

        var first = await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new(key) });
        var second = await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new(key) });

        await ( second.Value as Launch ).Should().BeEqualTo(first.Value as Launch);
        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
        await store.Entries.Keys.Single().Should().EndWith($":{key}");
    }

    // What a client that knows no key sends: an empty header, or a string of proto3, which has no null.
    [Test]
    public async Task Should_Run_Every_Request_Whose_Key_Is_Empty()
    {
        var store = new RecordingStore();
        await using var services = await Services(s => s.AddSingleton<IIdempotencyStore>(store));

        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("") });
        await Send(services, new LaunchRocket.Request("Starship") { IdempotencyKey = new("") });

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
        await store.Entries.Count.Should().BeEqualTo(0);
    }

    [Test]
    [MatrixDataSource]
    public async Task Should_Take_The_Longest_Key_With_Any_Operation_And_Caller([Matrix(1, 5000)] int operation, [Matrix(1, 5000)] int caller)
    {
        await using var services = await Services(s => Lengthen(s, operation, caller));
        var request = new LaunchRocket.Request("Falcon") { IdempotencyKey = new(new string('ü', 255)) };

        var first = await Send(services, request);
        var second = await Send(services, request);

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
        await ( second.Value as Launch ).Should().BeEqualTo(first.Value as Launch);
    }

    // A column of a database that is the key of a table has a length too.
    [Test]
    public async Task Should_Keep_Long_Keys_Apart_And_Within_A_Length()
    {
        var store = new RecordingStore();
        await using var services = await Services(s => Lengthen(s, 300, 300).AddSingleton<IIdempotencyStore>(store));
        var scope = (LongScope)services.GetRequiredService<IIdempotencyScope>();
        var key = new string('k', 254);

        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new(key + "1") });
        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new(key + "2") });
        scope.End = "b";
        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new(key + "1") });

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(3);
        await store.Entries.Keys.Max(static z => z.Length).Should().BeLessThanOrEqualTo(450);
    }

    // A store of the application's own finds its entries by these names, so they are as documented.
    [Test]
    [Arguments(254, true)]
    [Arguments(255, false)]
    public async Task Should_Store_A_Key_As_It_Is_While_It_Fits(int length, bool fits)
    {
        var store = new RecordingStore();
        await using var services = await Services(s => Lengthen(s, 100, 93).AddSingleton<IIdempotencyStore>(store));
        var key = new string('k', length);

        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new(key) });

        var full = $"{new string('o', 100)}@{new string('c', 93)}a:{key}";
        await full.Length.Should().BeEqualTo(fits ? 450 : 451);
        await store.Entries.Keys.Single().Should().BeEqualTo(fits ? full : $"#{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(full)))}");
    }

    private static IServiceCollection Lengthen(IServiceCollection services, int operation, int caller)
    {
        var inner = services.Last(static z => z.ServiceType == typeof(IIdempotentRequest<LaunchRocket.Request, LaunchRocket.Result>));
        services.Replace(
            ServiceDescriptor.Singleton<IIdempotentRequest<LaunchRocket.Request, LaunchRocket.Result>>(
                provider => new LongNamed(
                    (IIdempotentRequest<LaunchRocket.Request, LaunchRocket.Result>)( inner.ImplementationInstance
                     ?? inner.ImplementationFactory?.Invoke(provider) ?? ActivatorUtilities.CreateInstance(provider, inner.ImplementationType!) ),
                    new('o', operation)
                )
            )
        );
        return services.AddSingleton<IIdempotencyScope>(new LongScope(new('c', caller)));
    }

    private sealed class LongScope(string caller) : IIdempotencyScope
    {
        public string End { get; set; } = "a";
        public IdempotencyCaller GetCaller() => IdempotencyCaller.Named(caller + End);
    }

    private sealed class LongNamed(IIdempotentRequest<LaunchRocket.Request, LaunchRocket.Result> inner, string operation) : IIdempotentRequest<LaunchRocket.Request, LaunchRocket.Result>
    {
        public string Operation => operation;
        public string Hash(LaunchRocket.Request request, JsonSerializerOptions options) => inner.Hash(request, options);
        public LaunchRocket.Result KeyReused(UnprocessableEntity problem) => inner.KeyReused(problem);
        public LaunchRocket.Result KeyInUse(Conflict problem) => inner.KeyInUse(problem);
        public byte[]? Write(LaunchRocket.Result response, JsonSerializerOptions options) => inner.Write(response, options);
        public bool TryRead(ReadOnlyMemory<byte> entry, JsonSerializerOptions options, out LaunchRocket.Result response) => inner.TryRead(entry, options, out response);
    }
}
