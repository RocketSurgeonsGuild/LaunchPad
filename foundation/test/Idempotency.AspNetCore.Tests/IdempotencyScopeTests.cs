using System.Security.Claims;
using Idempotency.Tests;
using Joinery.Dovetail;
using Joinery.Dovetail.Joints;
using Keryx;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Idempotency.AspNetCore.Tests;

/// <summary>
///     Idempotency keys in an ASP.NET Core host: the ASP.NET Core package scopes a key to the authenticated user who sent it, so two users who
///     send the same key don't see each other's responses.
/// </summary>
public class IdempotencyScopeTests
{
    private static async Task<ServiceProvider> Services(Action<IServiceCollection>? configure = null)
    {
        var context = await DovetailContext.FromAsync(Imports.Joints());
        var configuration = new ConfigurationManager();
        await configuration.ApplyConfiguration(context);
        context.Set<IConfiguration>(configuration);

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        await services.ApplyService(context);
        services.AddSingleton<Handled>();
        services.AddJsonTypeInfoResolver(IdempotencyJsonContext.Default);
        configure?.Invoke(services);
        return services.BuildServiceProvider(true);
    }

    // Sends the request as an HTTP request of the user would: the mediator runs while the request's context is the current one.
    private static Task<TResponse> Send<TResponse>(IServiceProvider services, IRequest<TResponse> request, string? user) =>
        SendAs(services, request, user is null ? new() : User(new Claim(ClaimTypes.NameIdentifier, user)));

    private static ClaimsPrincipal User(params Claim[] claims) => new(SignedIn(claims));

    private static ClaimsIdentity SignedIn(params Claim[] claims) => new(claims, "Test");

    private static async Task<TResponse> SendAs<TResponse>(IServiceProvider services, IRequest<TResponse> request, ClaimsPrincipal user)
    {
        await using var scope = services.CreateAsyncScope();
        var http = new DefaultHttpContext { RequestServices = scope.ServiceProvider, User = user };
        scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext = http;
        try
        {
            return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request, TestContext.Current!.Execution.CancellationToken);
        }
        finally
        {
            scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext = null;
        }
    }

    [Test]
    public async Task Should_Run_The_Handler_For_Each_User_That_Sends_The_Same_Key()
    {
        await using var services = await Services();

        var alice = await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-1") }, "alice");
        var bob = await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-1") }, "bob");

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
        await ( bob.Value as Launch ).Should().NotBeEqualTo(alice.Value as Launch);
    }

    [Test]
    public async Task Should_Replay_The_Response_To_The_Same_User()
    {
        await using var services = await Services();

        var first = await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-2") }, "alice");
        var second = await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-2") }, "alice");

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
        await ( second.Value as Launch ).Should().BeEqualTo(first.Value as Launch);
    }

    [Test]
    public async Task Should_Scope_An_Anonymous_Request_To_The_Operation_Alone()
    {
        await using var services = await Services();

        var first = await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-3") }, null);
        var second = await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-3") }, null);
        var alice = await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-3") }, "alice");

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
        await ( second.Value as Launch ).Should().BeEqualTo(first.Value as Launch);
        await ( alice.Value as Launch ).Should().NotBeEqualTo(first.Value as Launch);
    }

    [Test]
    public async Task Should_Keep_A_User_Whose_Id_Has_A_Colon_Apart_From_Another()
    {
        await using var services = await Services();

        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("b:c") }, "a");
        await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("c") }, "a:b");

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
    }

    [Test]
    public async Task Should_Keep_Users_Apart_Whose_Tokens_Have_Only_A_Subject()
    {
        await using var services = await Services();
        var request = new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-5") };
        ClaimsPrincipal[] users =
        [
            User(new Claim("sub", "alice")),
            User(new Claim("sub", "bob")),
            // Another issuer's alice.
            User(new Claim("sub", "alice", null, "https://other.test")),
            // A cookie of the gateway beside the token of the user.
            new([SignedIn(new Claim("sub", "gateway")), SignedIn(new Claim("sub", "alice"))]),
            new([SignedIn(new Claim("sub", "gateway")), SignedIn(new Claim("sub", "bob"))]),
        ];

        var answers = new List<Launch?>();
        foreach (var user in users) answers.Add(( await SendAs(services, request, user) ).Value as Launch);

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(users.Length);
        foreach (var (user, answer) in users.Zip(answers)) await ( ( await SendAs(services, request, user) ).Value as Launch ).Should().BeEqualTo(answer);
        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(users.Length);
    }

    [Test]
    public async Task Should_Fail_For_A_Signed_In_Caller_Without_An_ID()
    {
        var store = new RecordingStore();
        await using var services = await Services(s => s.AddSingleton<IIdempotencyStore>(store));
        var request = new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-6") };
        ClaimsPrincipal[] callers =
        [
            User(new Claim(ClaimTypes.Name, "alice")),
            User(new Claim("sub", " ")),
            // A client application's token.
            User(new Claim("client_id", "alice's phone")),
            // An ID of an identity that isn't authenticated proves nothing.
            new([new ClaimsIdentity([new Claim("sub", "alice")]), SignedIn(new Claim(ClaimTypes.Name, "alice"))]),
            // The gateway's ID is the same for all of its users.
            new([SignedIn(new Claim("sub", "gateway")), SignedIn(new Claim(ClaimTypes.Email, "alice@example.test"))]),
        ];

        foreach (var caller in callers)
        {
            var thrown = await Assert.That(async () => await SendAs(services, request, caller)).Throws<InvalidOperationException>();
            await thrown!.Message.Should().StartWith(services.GetRequiredService<IIdempotentRequest<LaunchRocket.Request, LaunchRocket.Result>>().Operation);
            await thrown.Message.Should().Contain("register an IIdempotencyScope");
            await thrown.ToString().Should().NotContain("alice");
            await thrown.ToString().Should().NotContain("gateway");
        }

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(0);
        await store.Asked.Should().BeEqualTo(0);
        await store.Entries.Count.Should().BeEqualTo(0);
        // Without a key nothing is stored, and nobody has to know who it is.
        await ( ( await SendAs(services, request with { IdempotencyKey = null }, callers[0]) ).Value as Launch ).Should().NotBeNull();
    }

    [Test]
    public async Task Should_Not_Count_An_Identity_That_Is_Not_Authenticated()
    {
        await using var services = await Services();
        var request = new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-7") };

        // Only the ID of the second is proven.
        var alice = await SendAs(services, request, new ClaimsPrincipal([new ClaimsIdentity([new Claim("sub", "mallory")]), SignedIn(new Claim("sub", "alice"))]));
        await ( ( await SendAs(services, request, User(new Claim("sub", "alice"))) ).Value as Launch ).Should().BeEqualTo(alice.Value as Launch);

        // Nobody is signed in, whatever the identity says.
        var nobody = await SendAs(services, request, new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "alice")])));
        await ( ( await Send(services, request, null) ).Value as Launch ).Should().BeEqualTo(nobody.Value as Launch);
        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
    }

    [Test]
    public async Task Should_Do_What_The_Applications_Own_Scope_Says_Of_A_Caller()
    {
        var scope = new OwnScope();
        var store = new RecordingStore();
        await using var services = await Services(s => s.AddSingleton<IIdempotencyStore>(store).AddSingleton<IIdempotencyScope>(scope));
        var request = new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-8") };

        // What a scope says that found no name, one that no store can tell from another, and what one says that forgot to say anything.
        foreach (var unknown in new[] { IdempotencyCaller.Unknown, IdempotencyCaller.Named(null), IdempotencyCaller.Named(" "), IdempotencyCaller.Named("\ud800"), default })
        {
            scope.Caller = unknown;
            await Assert.That(async () => await Send(services, request, "alice")).Throws<InvalidOperationException>();
        }

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(0);
        await store.Asked.Should().BeEqualTo(0);

        scope.Caller = IdempotencyCaller.Anonymous;
        var first = await Send(services, request, "alice");
        await ( ( await Send(services, request, "bob") ).Value as Launch ).Should().BeEqualTo(first.Value as Launch);
        // As the key of an anonymous request is stored.
        await store.Entries.Keys.Single().Should().BeEqualTo($"{services.GetRequiredService<IIdempotentRequest<LaunchRocket.Request, LaunchRocket.Result>>().Operation}:launch-8");
    }

    /// <summary>The scope the docs have for client applications. The JWT handler renames "sub" unless it is told not to.</summary>
    [Test]
    [Arguments("sub")]
    [Arguments(ClaimTypes.NameIdentifier)]
    public async Task Should_Keep_The_Users_Of_One_Client_Apart_In_The_Documented_Scope(string id)
    {
        await using var services = await Services(s => s.AddSingleton<IIdempotencyScope, ClientIdempotencyScope>());
        var request = new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-9") };
        ClaimsPrincipal[] callers =
        [
            User(new Claim(id, "alice"), new Claim("client_id", "web")),
            User(new Claim(id, "bob"), new Claim("client_id", "web")),
            User(new Claim("client_id", "web")),
            User(new Claim("client_id", "phone")),
            User(new Claim("client_id", "web", null, "https://other.test")),
            User(new Claim(id, "web")),
        ];

        var answers = new List<Launch?>();
        foreach (var caller in callers) answers.Add(( await SendAs(services, request, caller) ).Value as Launch);

        await answers.Distinct().Count().Should().BeEqualTo(callers.Length);
        await ( ( await SendAs(services, request, callers[2]) ).Value as Launch ).Should().BeEqualTo(answers[2]);
        // Neither a user nor a client, or more than the client.
        await Assert.That(async () => await SendAs(services, request, User(new Claim("client_id", " ")))).Throws<InvalidOperationException>();
        await Assert.That(async () => await SendAs(services, request, User(new Claim(id, " "), new Claim("client_id", "web")))).Throws<InvalidOperationException>();
        await Assert.That(async () => await SendAs(services, request, new([SignedIn(new Claim("client_id", "web")), SignedIn(new Claim(ClaimTypes.Name, "alice"))]))).Throws<InvalidOperationException>();
    }

    [Test]
    public async Task Should_Keep_Users_Of_Two_Schemes_Apart_Whose_Ids_Have_No_Issuer()
    {
        await using var services = await Services();
        var request = new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-10") };

        await SendAs(services, request, new(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, "1")], "Identity.Application")));
        await SendAs(services, request, new(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, "1")], "ApiKey")));

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
    }

    [Test]
    public async Task Should_Say_Nothing_Of_A_Caller_Where_It_Is_Written()
    {
        await IdempotencyCaller.Named("alice").ToString().Should().BeEqualTo("Named");
        await IdempotencyCaller.Anonymous.ToString().Should().BeEqualTo("Anonymous");
        await IdempotencyCaller.Unknown.ToString().Should().BeEqualTo("Unknown");
    }

    [Test]
    public async Task Should_Use_The_Applications_Own_Scope_Instead_Of_The_User()
    {
        // Both users belong to one tenant, and the application scopes keys to the tenant.
        await using var services = await Services(s => s.AddSingleton<IIdempotencyScope>(new TenantScope("rockets-inc")));

        var alice = await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-4") }, "alice");
        var bob = await Send(services, new LaunchRocket.Request("Falcon") { IdempotencyKey = new("launch-4") }, "bob");

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
        await ( bob.Value as Launch ).Should().BeEqualTo(alice.Value as Launch);
    }

    private sealed class OwnScope : IIdempotencyScope
    {
        public IdempotencyCaller Caller { get; set; }
        public IdempotencyCaller GetCaller() => Caller;
    }

    private sealed class TenantScope(string tenant) : IIdempotencyScope
    {
        public IdempotencyCaller GetCaller() => IdempotencyCaller.Named(tenant);
    }
}
