using System.Security.Claims;

using Idempotency.Tests;

using Keryx;

using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Authorization.Tests;

/// <summary>A stored answer belongs to the caller the check used, also for a request that anyone may send.</summary>
public class IdempotencyCallerTests
{
    private const string Issuer = "https://issuer.test";
    private static readonly SaveNote.Request Request = new("Ready to launch") { IdempotencyKey = new("note-1"), };

    private static async Task<(Application Application, RecordingStore Store)> Create(Action<IServiceCollection>? configure = null)
    {
        var store = new RecordingStore();
        return (await Application.Create(
                     services =>
                     {
                         services.AddSingleton<IIdempotencyStore>(store);
                         configure?.Invoke(services);
                     }
                 ), store);
    }

    private static ClaimsPrincipal User(params Claim[] claims) => new(new ClaimsIdentity(claims, "Test"));

    private static async Task<Note> Save(Application application, ClaimsPrincipal? caller, SaveNote.Request? request = null) =>
        (Note)( await application.Send(request ?? Request, caller) ).Value!;

    private static string Key(RecordingStore store) => store.Entries.Keys.Single();

    [Test]
    public async Task Should_Give_Each_User_Their_Own_Answer_To_An_Open_Request()
    {
        var (application, store) = await Create();
        await using var _ = application;
        var alice = await Save(application, Callers.Named("alice"));
        var bob = await Save(application, Callers.Named("bob"));
        var nobody = await Save(application, Callers.Anonymous());
        await alice.By.Should().BeEqualTo("alice");
        await bob.By.Should().BeEqualTo("bob");
        await nobody.By.Should().BeEqualTo("nobody");
        await store.Entries.Count.Should().BeEqualTo(3);

        await ( await Save(application, Callers.Named("alice")) ).Should().BeEqualTo(alice);
        await ( await Save(application, Callers.Named("bob")) ).Should().BeEqualTo(bob);
        await application.Handled.Should().BeEqualTo(3);
    }

    [Test]
    public async Task Should_Store_The_Answer_Under_The_Issuer_The_ID_And_The_Client()
    {
        var (application, store) = await Create();
        await using var _ = application;
        await Save(application, User(new("sub", "a:l/ice", null, Issuer), new("azp", "web app")));

        // The behavior escapes the whole caller once more.
        var caller = $"user:{Uri.EscapeDataString(Issuer)}:a%3Al%2Fice:web%20app";
        await Key(store).Should().BeEqualTo($"Authorization.Tests.SaveNote.Request@{Uri.EscapeDataString(caller)}:note-1");
    }

    [Test]
    public async Task Should_Keep_Callers_Apart_That_Differ_In_One_Part()
    {
        var (application, store) = await Create();
        await using var _ = application;
        ClaimsPrincipal[] callers =
        [
            User(new Claim("sub", "alice", null, Issuer)),
            User(new Claim("sub", "alice", null, "https://other.test")),
            User(new("sub", "alice", null, Issuer), new("client_id", "web")),
            User(new("sub", "alice", null, Issuer), new("client_id", "phone")),
            // Joined without escaping, the next two would be the same.
            User(new Claim("sub", "b:c", null, "a")),
            User(new Claim("sub", "c", null, "a:b")),
            // A cookie, and the same one with somebody's token.
            new([Callers.Identity("carol")]),
            new([Callers.Identity("carol"), Callers.Identity("dave")]),
            new([Callers.Identity("carol"), Callers.Identity("erin")]),
            // Two ways to sign in, whose claims name no issuer: their users may have the same IDs.
            new(new ClaimsIdentity([new("sub", "frank")], "Cookies")),
            new(new ClaimsIdentity([new("sub", "frank")], "ApiKey")),
            // A user who chose the name of a service.
            User(new Claim(ClaimTypes.NameIdentifier, "service:cleaner")),
        ];
        foreach (var caller in callers) await Save(application, caller);
        await using (var scope = application.Services.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope(new ServiceIdentity("cleaner")))
        {
            await scope.ServiceProvider.GetRequiredService<ISender>().Send(Request);
        }

        await application.Handled.Should().BeEqualTo(callers.Length + 1);
        await store.Entries.Count.Should().BeEqualTo(callers.Length + 1);
    }

    [Test]
    public async Task Should_Replay_The_Answer_Of_A_Service_To_The_Same_Service()
    {
        var (application, store) = await Create();
        await using var _ = application;
        var scopes = application.Services.GetRequiredService<IServiceScopeFactory>();
        var answers = new List<Note>();
        foreach (var name in new[] { "cleaner", "cleaner", "launch-watcher" })
        {
            await using var scope = scopes.CreateAsyncScope(new ServiceIdentity(name));
            answers.Add((Note)( await scope.ServiceProvider.GetRequiredService<ISender>().Send(Request) ).Value!);
        }

        await answers[1].Should().BeEqualTo(answers[0]);
        await answers[2].By.Should().BeEqualTo("launch-watcher");
        await store.Entries.Keys.Should().Contain($"Authorization.Tests.SaveNote.Request@{Uri.EscapeDataString("service:cleaner")}:note-1");
    }

    [Test]
    public async Task Should_Fail_For_A_Signed_In_Caller_Without_An_ID()
    {
        var (application, store) = await Create();
        await using var _ = application;
        ClaimsPrincipal[] callers =
        [
            User(new Claim(ClaimTypes.Name, "alice")),
            User(new Claim("sub", " ")),
            // A client's name isn't enough: its users would share the key.
            User(new Claim("client_id", "web")),
            // An ID of an identity that isn't authenticated proves nothing.
            new([new ClaimsIdentity([new("sub", "alice")]), new ClaimsIdentity([new(ClaimTypes.Name, "alice")], "Test")]),
            // The gateway's ID is the same for all of its users.
            new([Callers.Identity("gateway"), new ClaimsIdentity([new(ClaimTypes.Email, "alice@example.test")], "Test")]),
        ];
        foreach (var caller in callers)
        {
            var thrown = await Assert.That(async () => await application.Send(Request, caller)).Throws<InvalidOperationException>();
            await thrown!.Message.Should().StartWith("Authorization.Tests.SaveNote.Request was sent with an idempotency key by a caller that can't be told from others");
            await thrown.Message.Should().Contain("register an IIdempotencyScope");
            await thrown.ToString().Should().NotContain("alice");
            await thrown.ToString().Should().NotContain("gateway");
        }

        await application.Handled.Should().BeEqualTo(0);
        await store.Entries.Count.Should().BeEqualTo(0);
        await store.Asked.Should().BeEqualTo(0);
        // Without a key nothing is stored, and nobody has to know who it is.
        await ( await Save(application, callers[0], Request with { IdempotencyKey = null }) ).By.Should().BeEqualTo("alice");
    }

    [Test]
    public async Task Should_Not_Store_An_Answer_For_The_Caller_Of_The_Handler_That_Sent_The_Request_For_Another()
    {
        var (application, store) = await Create();
        await using var _ = application;
        var alice = Callers.Named("alice");
        // A scope the handler opened without saying whose it is.
        await Assert.That(async () => await application.Send(new SavesNoteForAnother.Request(Request, null), alice)).Throws<InvalidOperationException>();
        var services = await application.Send(new SavesNoteForAnother.Request(Request, new("cleaner")), alice);
        await services.By.Should().BeEqualTo("cleaner");
        await store.Entries.Keys.Any(key => key.Contains("alice", StringComparison.Ordinal)).Should().BeFalse();

        // It isn't alice's when she sends it herself, and hers isn't the service's.
        var hers = await Save(application, alice);
        await hers.By.Should().BeEqualTo("alice");
        await ( await application.Send(new SavesNoteForAnother.Request(Request, new("cleaner")), alice) ).Should().BeEqualTo(services);
    }

    [Test]
    public async Task Should_Not_Store_An_Answer_For_A_Caller_Whose_Scope_Has_Ended()
    {
        var (application, store) = await Create();
        await using var _ = application;
        var scope = application.Scope(Callers.Named("alice"));
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var hers = (Note)( await sender.Send(Request) ).Value!;
        await scope.DisposeAsync();

        await Assert.That(async () => await sender.Send(Request)).Throws<InvalidOperationException>();
        await ( (Note)( await sender.Send(Request with { IdempotencyKey = null }) ).Value! ).By.Should().BeEqualTo("nobody");
        await store.Entries.Values.Should().HaveSingleItem();
        await hers.By.Should().BeEqualTo("alice");
    }

    /// <summary>Alice's and Bob's handlers each open a scope and say nothing of whose it is: it isn't nobody's, so neither gets the other's answer.</summary>
    [Test]
    public async Task Should_Not_Store_An_Answer_Where_Nothing_Says_Who_The_Caller_Is()
    {
        var (application, store) = await Create();
        await using var _ = application;
        await Assert.That(async () => await Save(application, null)).Throws<InvalidOperationException>();
        await application.Handled.Should().BeEqualTo(0);
        await store.Asked.Should().BeEqualTo(0);
        await ( await Save(application, null, Request with { IdempotencyKey = null }) ).By.Should().BeEqualTo("nobody");
    }

    [Test]
    public async Task Should_Keep_The_Answers_Of_Requests_That_Run_At_The_Same_Time_Apart()
    {
        var (application, _) = await Create();
        await using var __ = application;
        var answers = await Task.WhenAll(Enumerable.Range(0, 100).Select(async i => (Expected: $"user-{i}", Answer: await Save(application, Callers.Named($"user-{i}")))));
        foreach (var (expected, answer) in answers) await answer.By.Should().BeEqualTo(expected);
    }

    [Test]
    public async Task Should_Throw_When_No_Check_Ran()
    {
        var (application, _) = await Create();
        await using var __ = application;
        var scope = application.Services.GetRequiredService<IIdempotencyScope>();
        var thrown = await Assert.That(scope.GetCaller).Throws<InvalidOperationException>();
        await thrown!.Message.Should().StartWith("Nothing says whose idempotency key this is");
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Keep_The_Applications_Own_Scope(bool before)
    {
        var services = new ServiceCollection();
        if (before) services.AddSingleton<IIdempotencyScope, TenantScope>();
        await Application.AddTo(services, new());
        if (!before) services.AddSingleton<IIdempotencyScope, TenantScope>();
        await using var application = new Application(services.BuildServiceProvider(true), new());

        var alice = await Save(application, Callers.Named("alice"));
        await ( await Save(application, Callers.Named("bob")) ).Should().BeEqualTo(alice);
    }

    private sealed class TenantScope : IIdempotencyScope
    {
        public IdempotencyCaller GetCaller() => IdempotencyCaller.Named("rockets-inc");
    }
}
