using System.Security.Claims;

using HotChocolate.AspNetCore;
using HotChocolate.AspNetCore.Subscriptions;
using HotChocolate.AspNetCore.Subscriptions.Protocols;
using HotChocolate.Execution;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Authorization.HotChocolate;

namespace Authorization.HotChocolate.Tests;

/// <summary>The caller of an operation over a WebSocket, and of a subscription: the user who opened it, whoever else is around.</summary>
public class WebSocketCallerTests
{
    private const string News = "subscription { news { text subscribedBy whoAmI whoAmIInItsScope whoAreWe whoAreWeInItsScope whoLoads } }";

    private static string Of(System.Text.Json.Nodes.JsonNode result)
    {
        var news = result["data"]!["news"]!;
        // Whoever asked for the news, and as whom each of its fields sends: once when they all agree.
        var everyone = news.AsObject().Where(it => it.Key != "text").Select(it => it.Value!.ToString()).ToArray();
        return $"{news["text"]}: {( everyone.Distinct().Count() == 1 ? everyone[0] : news.ToJsonString() )}";
    }

    [Test]
    public async Task Should_Not_Take_A_Connection_Nobody_Signed_In_For_As_Nobody()
    {
        await using var app = await Application.Start();
        await using var alice = await Connection.Open(app, Application.Alice);
        await using var nobody = await Connection.Open(app, null);
        const string operation = "mutation { isCallerUnknown(request: { rocket: \"Falcon\" }) { by } }";

        await ( await alice.Execute(operation) )["data"]!["isCallerUnknown"]!["by"]!.ToString().Should().BeEqualTo("known");
        await ( await nobody.Execute(operation) )["data"]!["isCallerUnknown"]!["by"]!.ToString().Should().BeEqualTo("unknown");
        // The one who sent an HTTP request is known to be nobody.
        await ( await app.Post(null, operation) )["data"]!["isCallerUnknown"]!["by"]!.ToString().Should().BeEqualTo("known");
    }

    [Test]
    public async Task Should_Have_The_User_Who_Opened_The_Connection()
    {
        await using var app = await Application.Start();
        await using var alice = await Connection.Open(app, Application.Alice);
        await using var bob = await Connection.Open(app, Application.Bob);
        await using var nobody = await Connection.Open(app, null);

        foreach (var (connection, name, launched) in ((Connection, string, string)[])[(alice, "alice", "alice"), (bob, "bob", "FORBIDDEN"), (nobody, "Unauthorized", "UNAUTHENTICATED")])
        {
            var data = ( await connection.Execute("{ whoAmI whoAmIInItsScope pads { whoAmI } }") )["data"]!;
            await data["whoAmI"]!.ToString().Should().BeEqualTo(name);
            await data["whoAmIInItsScope"]!.ToString().Should().BeEqualTo(name);
            await data["pads"]![0]!["whoAmI"]!.ToString().Should().BeEqualTo(name);
            var launch = await connection.Execute("mutation { launchRocket(request: { rocket: \"Falcon\" }) { by } }");
            await ( launch["errors"] is { } ? launch.Answer("launchRocket") : launch["data"]!["launchRocket"]!["by"]!.ToString() ).Should().BeEqualTo(launched);
        }
    }

    /// <summary>Bob's request raises the event, and runs the code that hands it to alice's subscription.</summary>
    [Test]
    public async Task Should_Have_The_Subscriber_In_An_Event_That_Another_User_Raised()
    {
        await using var app = await Application.Start();
        await using var alice = await Connection.Open(app, Application.Alice);
        await using var bob = await Connection.Open(app, Application.Bob);
        await using var nobody = await Connection.Open(app, null);
        await alice.Subscribe(News);
        await bob.Subscribe(News);
        await nobody.Subscribe(News);
        await app.Services.GetRequiredService<Listeners>().Wait(3);

        foreach (var (user, name) in ((string?, string)[])[(Application.Bob, "bob"), (Application.Dana, "dana"), (null, "nobody"), (Application.Alice, "alice")])
        {
            var announced = await app.Post(user, $"mutation {{ announce(request: {{ text: \"from {name}\" }}) {{ by }} }}");
            await announced["data"]!["announce"]!["by"]!.ToString().Should().BeEqualTo(name);
            await Of(await alice.Next()).Should().BeEqualTo($"from {name}: alice");
            await Of(await bob.Next()).Should().BeEqualTo($"from {name}: bob");
            await Of(await nobody.Next()).Should().BeEqualTo($"from {name}: Unauthorized");
        }
    }

    /// <summary>An application that says itself who the caller is, also that this user is nobody: the user of the connection never takes their place.</summary>
    [Test]
    [Arguments(null, "Unauthorized", "UNAUTHENTICATED")]
    [Arguments(Application.Dana, "dana", "FORBIDDEN")]
    public async Task Should_Have_Whom_The_Applications_Own_Provider_Names(string? caller, string name, string launched)
    {
        await using var app = await Application.Start(configure: builder => builder.Services.AddScoped<ICallerProvider>(_ => new OwnProvider(caller)));
        await using var alice = await Connection.Open(app, Application.Alice);

        foreach (var (operation, field, answer) in ((string, string, string)[])
                 [
                     ("{ whoAmI }", "whoAmI", name),
                     ("{ whoAmIInItsScope }", "whoAmIInItsScope", name),
                     ("mutation { launchRocket(request: { rocket: \"Falcon\" }) { by } }", "launchRocket", launched),
                 ])
        {
            await ( await app.Post(Application.Alice, operation) ).Answer(field).Should().BeEqualTo(answer);
            await ( await alice.Execute(operation) ).Answer(field).Should().BeEqualTo(answer);
        }

        await alice.Subscribe(News);
        await app.Services.GetRequiredService<Listeners>().Wait(1);
        await app.Post(Application.Bob, "mutation { announce(request: { text: \"one\" }) { by } }");
        await Of(await alice.Next()).Should().BeEqualTo($"one: {name}");
    }

    /// <summary>Nothing but the scope of the event, where an application resolves queries in the scope of their operation.</summary>
    [Test]
    public async Task Should_Have_The_Subscriber_Where_No_Field_Has_A_Scope_Of_Its_Own()
    {
        await using var app = await Application.Start(schema => schema.ModifyOptions(options => options.DefaultQueryDependencyInjectionScope = DependencyInjectionScope.Request));
        await using var alice = await Connection.Open(app, Application.Alice);
        await ( await alice.Execute("{ whoAmI }") ).Answer("whoAmI").Should().BeEqualTo("alice");
        await alice.Subscribe(News);
        await app.Services.GetRequiredService<Listeners>().Wait(1);
        await app.Post(Application.Bob, "mutation { announce(request: { text: \"one\" }) { by } }");
        await Of(await alice.Next()).Should().BeEqualTo("one: alice");
    }

    /// <summary>One field alone, which nothing before it gave the caller to the scope Hot Chocolate opened for the event.</summary>
    [Test]
    [MatrixDataSource]
    public async Task Should_Have_The_Subscriber_In_The_First_Field_Of_An_Event(
        [Matrix("headline", "headlineInItsScope")] string root,
        [Matrix("whoAmI", "whoAmIInItsScope", "whoAreWe", "whoAreWeInItsScope", "whoLoads")] string field
    )
    {
        await using var app = await Application.Start();
        await using var alice = await Connection.Open(app, Application.Alice);
        await alice.Subscribe($"subscription {{ news: {root} {{ text {field} }} }}");
        await app.Services.GetRequiredService<Listeners>().Wait(1);
        await app.Post(Application.Bob, "mutation { announce(request: { text: \"one\" }) { by } }");
        await Of(await alice.Next()).Should().BeEqualTo("one: alice");
    }

    [Test]
    public async Task Should_Have_The_Subscriber_Over_Server_Sent_Events()
    {
        await using var app = await Application.Start();
        using var alice = await app.Listen(Application.Alice, News);
        using var nobody = await app.Listen(null, News);
        await app.Services.GetRequiredService<Listeners>().Wait(2);
        await app.Post(Application.Bob, "mutation { announce(request: { text: \"one\" }) { by } }");
        await Of(await alice.NextEvent()).Should().BeEqualTo("one: alice");
        await Of(await nobody.NextEvent()).Should().BeEqualTo("one: Unauthorized");
    }

    [Test]
    public async Task Should_End_The_Caller_With_The_Event()
    {
        await using var app = await Application.Start();
        await using var alice = await Connection.Open(app, Application.Alice);
        await alice.Subscribe(News);
        await app.Services.GetRequiredService<Listeners>().Wait(1);
        await app.Post(Application.Bob, "mutation { announce(request: { text: \"one\" }) { by } }");
        await Of(await alice.Next()).Should().BeEqualTo("one: alice");
        // The connection and its subscription are still open.
        var kept = app.Services.GetRequiredService<KeptSenders>()["alice"];
        var until = DateTimeOffset.UtcNow.AddSeconds(20);
        string who;
        while (( who = await Sends.Who(kept, Application.Cancellation) ) != "Unauthorized" && DateTimeOffset.UtcNow < until) await Task.Delay(20, Application.Cancellation);
        await who.Should().BeEqualTo("Unauthorized");
    }

    /// <summary>The ambient <c>HttpContext</c> is alice's own, and still nobody said whose the operation is.</summary>
    [Test]
    public async Task Should_Have_No_Caller_With_An_Interceptor_That_Does_Not_Call_Its_Base()
    {
        await using var app = await Application.Start(schema => schema.AddSocketSessionInterceptor<SaysNothing>());
        await using var alice = await Connection.Open(app, Application.Alice);
        await ( await alice.Execute("{ whoAmI }") ).Answer("whoAmI").Should().BeEqualTo("Unauthorized");
        await ( await alice.Execute("{ whoAmIInItsScope }") ).Answer("whoAmIInItsScope").Should().BeEqualTo("Unauthorized");
        await ( await alice.Execute("mutation { launchRocket(request: { rocket: \"Falcon\" }) { by } }") ).Answer("launchRocket").Should().BeEqualTo("UNAUTHENTICATED");
        await alice.Subscribe(News);
        await app.Services.GetRequiredService<Listeners>().Wait(1);
        await app.Post(Application.Alice, "mutation { announce(request: { text: \"one\" }) { by } }");
        await Of(await alice.Next()).Should().BeEqualTo("one: Unauthorized");
        // Over HTTP nothing changed.
        await ( await app.Post(Application.Alice, "{ whoAmI }") ).Answer("whoAmI").Should().BeEqualTo("alice");
    }

    /// <summary>A browser can't send a header with a WebSocket, so applications sign the user in from its first message.</summary>
    [Test]
    public async Task Should_Have_The_User_Whom_The_First_Message_Signs_In()
    {
        await using var app = await Application.Start(schema => schema.AddSocketSessionInterceptor<SignsInFromTheFirstMessage>());
        await using var alice = await Connection.Open(app, null, payload: new() { ["user"] = Application.Alice });
        await using var bob = await Connection.Open(app, null, payload: new() { ["user"] = Application.Bob });
        await ( await alice.Execute("{ whoAmI }") ).Answer("whoAmI").Should().BeEqualTo("alice");
        await ( await bob.Execute("{ whoAmI }") ).Answer("whoAmI").Should().BeEqualTo("bob");
    }

    /// <summary>The joint knows the default schema only. In another one nobody is the caller until it says so too.</summary>
    [Test]
    [Arguments(false, "Unauthorized")]
    [Arguments(true, "alice")]
    public async Task Should_Have_The_User_In_Another_Schema_That_Asks_For_It(bool asks, string expected)
    {
        await using var app = await Application.Start(
            configure: builder =>
            {
                var other = builder.Services.AddGraphQLServer("other").AddLaunches();
                if (asks) other.UseOperationCaller();
            },
            map: app => app.MapGraphQL("/other", "other")
        );
        await using var alice = await Connection.Open(app, Application.Alice, "/other");
        await ( await alice.Execute("{ whoAmI }") ).Answer("whoAmI").Should().BeEqualTo(expected);
        await ( await app.Post(Application.Alice, "{ whoAmI }", "/other") ).Answer("whoAmI").Should().BeEqualTo("alice");
    }

    /// <summary>The application wraps LaunchPad's provider: it learns the user of the connection from it, and its own answer counts.</summary>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Have_Whom_A_Provider_Around_LaunchPads_Names(bool refuses)
    {
        await using var app = await Application.Start(configure: builder => builder.Host.UseServiceProviderFactory(new Decorating(inner => new Around(inner, refuses))));
        await using var alice = await Connection.Open(app, Application.Alice);

        foreach (var operation in new[] { "{ whoAmI }", "{ whoAmIInItsScope }" })
        {
            var overHttp = ( await app.Post(Application.Alice, operation) ).Answer(operation.Trim('{', '}', ' '));
            await ( await alice.Execute(operation) ).Answer(operation.Trim('{', '}', ' ')).Should().BeEqualTo(overHttp);
            await overHttp.Contains("alice", StringComparison.Ordinal).Should().BeEqualTo(!refuses);
        }

        await alice.Subscribe(News);
        await app.Services.GetRequiredService<Listeners>().Wait(1);
        await app.Post(Application.Bob, "mutation { announce(request: { text: \"one\" }) { by } }");
        await ( await alice.Next() ).ToString().Contains("alice", StringComparison.Ordinal).Should().BeEqualTo(!refuses);
    }

    /// <summary>A registration that answers with no provider is one all the same, and nobody else is asked in its place.</summary>
    [Test]
    public async Task Should_Have_Nobody_Where_The_Registered_Provider_Is_Null()
    {
        await using var app = await Application.Start(configure: builder => builder.Services.AddScoped<ICallerProvider>(static _ => null!));
        await using var alice = await Connection.Open(app, Application.Alice);

        // Its handler injects no provider, which would fail first.
        const string scrub = "mutation { scrubLaunch(request: { rocket: \"Falcon\" }) }";
        await ( await app.Post(Application.Alice, scrub) ).Answer("scrubLaunch").Should().BeEqualTo("UNAUTHENTICATED");
        await ( await alice.Execute(scrub) ).Answer("scrubLaunch").Should().BeEqualTo("UNAUTHENTICATED");
    }

    /// <summary>
    ///     A server without <c>Rocket.Surgery.LaunchPad.Authorization.AspNetCore</c>: the user of the connection is the caller where there is nobody to
    ///     ask, and never in place of whom the application's own provider names.
    /// </summary>
    [Test]
    [Arguments(false, null, "true", "FORBIDDEN", "UNAUTHENTICATED")]
    [Arguments(true, null, "UNAUTHENTICATED", "UNAUTHENTICATED", "UNAUTHENTICATED")]
    [Arguments(true, Application.Dana, "FORBIDDEN", "FORBIDDEN", "FORBIDDEN")]
    [Arguments(true, Application.Alice, "true", "true", "true")]
    public async Task Should_Have_The_User_Of_The_Connection_Only_Where_No_Provider_Is_Registered(bool hasOwn, string? caller, string toAlice, string toBob, string toNobody)
    {
        await using var app = await Application.Start(
            configure: builder => builder.Host.UseServiceProviderFactory(new WithoutLaunchPadsProvider(hasOwn ? new OwnProvider(caller) : null))
        );

        foreach (var (user, answer) in ((string?, string)[])[(Application.Alice, toAlice), (Application.Bob, toBob), (null, toNobody)])
        {
            await using var connection = await Connection.Open(app, user);
            // Its handler injects no provider, which this server doesn't have.
            await ( await connection.Execute("mutation { scrubLaunch(request: { rocket: \"Falcon\" }) }") ).Answer("scrubLaunch").Should().BeEqualTo(answer);
        }
    }

    private sealed class Around(ICallerProvider inner, bool refuses) : ICallerProvider
    {
        public async ValueTask<ClaimsPrincipal?> GetCallerAsync(CancellationToken cancellationToken) =>
            await inner.GetCallerAsync(cancellationToken) is { } user && !refuses ? user : null;
    }

    // Wraps what is registered once the joints have run, as a container's decorator does.
    private sealed class Decorating(Func<ICallerProvider, ICallerProvider> decorate) : IServiceProviderFactory<IServiceCollection>
    {
        public IServiceCollection CreateBuilder(IServiceCollection services) => services;

        public IServiceProvider CreateServiceProvider(IServiceCollection services)
        {
            var inner = services.Single(static it => it.ServiceType == typeof(ICallerProvider));
            services.Remove(inner);
            services.AddScoped(provider => decorate((ICallerProvider)inner.ImplementationFactory!(provider)));
            return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        }
    }

    private sealed class WithoutLaunchPadsProvider(ICallerProvider? own) : IServiceProviderFactory<IServiceCollection>
    {
        public IServiceCollection CreateBuilder(IServiceCollection services) => services;

        public IServiceProvider CreateServiceProvider(IServiceCollection services)
        {
            services.RemoveAll<ITransportCaller>().RemoveAll<ICallerProvider>();
            if (own is { }) services.AddSingleton(own);
            return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        }
    }

    private sealed class OwnProvider(string? caller) : ICallerProvider
    {
        public ValueTask<ClaimsPrincipal?> GetCallerAsync(CancellationToken cancellationToken) => new(caller is null ? null : HeaderAuthenticationHandler.User(caller));
    }

    private sealed class SaysNothing : DefaultSocketSessionInterceptor
    {
        public override ValueTask OnRequestAsync(ISocketSession session, string operationSessionId, OperationRequestBuilder requestBuilder, CancellationToken cancellationToken = default) => default;
    }

    private sealed class SignsInFromTheFirstMessage : DefaultSocketSessionInterceptor
    {
        public override ValueTask<ConnectionStatus> OnConnectAsync(ISocketSession session, IOperationMessagePayload connectionInitMessage, CancellationToken cancellationToken = default)
        {
            session.Connection.HttpContext.User = HeaderAuthenticationHandler.User(connectionInitMessage.Payload!.Value.GetProperty("user").GetString()!);
            return new(ConnectionStatus.Accept());
        }
    }
}
