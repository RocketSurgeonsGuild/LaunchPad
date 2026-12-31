using System.Text.Json.Nodes;

using HotChocolate;
using HotChocolate.Execution;
using HotChocolate.Resolvers;
using HotChocolate.Subscriptions;

using Keryx;

using Microsoft.Extensions.DependencyInjection;

namespace Authorization.HotChocolate.Tests;

/// <summary>
///     Hot Chocolate makes a resolver class once, with the services of the operation that needs it first, and keeps it for everybody. One that takes
///     the mediator in its constructor sends as nobody for all others, and never as the user who came first.
/// </summary>
public class ResolverClassTests
{
    private const string Kept = "subscription { kept { text } }";

    [Test]
    public async Task Should_Not_Send_As_The_User_Who_Subscribed_First()
    {
        await using var app = await Application.Start(schema => schema.AddTypeExtension<KeepsForSubscriptions>());
        await using var alice = await Connection.Open(app, Application.Alice);
        await using var bob = await Connection.Open(app, Application.Bob);
        await using var nobody = await Connection.Open(app, null);
        foreach (var connection in (Connection[])[alice, bob, nobody])
        {
            await connection.Subscribe(Kept);
            await app.Services.GetRequiredService<Listeners>().Wait(1);
        }

        using var overHttp = await app.Listen(Application.Dana, Kept);
        await app.Services.GetRequiredService<Listeners>().Wait(1);

        // Alice's subscription is open, and so is the scope whose mediator the classes keep.
        foreach (var text in (string[])["one", "two"])
        {
            await app.Post(Application.Alice, $"mutation {{ announce(request: {{ text: \"{text}\" }}) {{ by }} }}");
            await Text(await alice.Next()).Should().BeEqualTo("alice subscribed, alice");
            await Text(await bob.Next()).Should().BeEqualTo("Unauthorized subscribed, Unauthorized");
            await Text(await nobody.Next()).Should().BeEqualTo("Unauthorized subscribed, Unauthorized");
            await Text(await overHttp.NextEvent()).Should().BeEqualTo("Unauthorized subscribed, Unauthorized");
        }

        static string Text(JsonNode result) => result["data"]?["kept"]?["text"]?.ToString() ?? result.ToJsonString();
    }

    /// <summary>The first event makes the class of the fields, whose own scope has ended by the next.</summary>
    [Test]
    public async Task Should_Not_Send_As_The_User_Of_The_First_Event()
    {
        await using var app = await Application.Start(schema => schema.AddTypeExtension<KeepsForNews>());
        // One field alone, as fields that use the kept mediator for the first time at once can find its scope ended, which is an error.
        await using var first = await Connection.Open(app, Application.Alice);
        await first.Subscribe("subscription { news: headline { whoKeeps } }");
        await app.Services.GetRequiredService<Listeners>().Wait(1);
        await app.Post(Application.Dana, "mutation { announce(request: { text: \"zero\" }) { by } }");
        await ( await first.Next() )["data"]!["news"]!["whoKeeps"]!.ToString().Should().BeEqualTo("alice");

        await using var alice = await Connection.Open(app, Application.Alice);
        await using var bob = await Connection.Open(app, Application.Bob);
        await alice.Subscribe("subscription { news: headline { whoKeeps whoKeepsInItsScope } }");
        await app.Services.GetRequiredService<Listeners>().Wait(1);
        await bob.Subscribe("subscription { news: headline { whoKeeps whoKeepsInItsScope } }");
        await app.Services.GetRequiredService<Listeners>().Wait(1);
        for (var i = 0; i < 3; i++)
        {
            await app.Post(Application.Dana, "mutation { announce(request: { text: \"one\" }) { by } }");
            var toAlice = ( await alice.Next() )["data"]!["news"]!.AsObject().Select(it => it.Value!.ToString());
            var toBob = ( await bob.Next() )["data"]!["news"]!.AsObject().Select(it => it.Value!.ToString());
            await toAlice.Should().All(it => it is "alice" or "Unauthorized");
            await toBob.Should().All(it => it is "bob" or "Unauthorized");
        }
    }

    /// <summary>Alice's query is still running when bob's uses the class it made. One that is a scoped service is made for each of them.</summary>
    [Test]
    [Arguments(false, "Unauthorized")]
    [Arguments(true, "bob")]
    public async Task Should_Not_Send_As_The_User_Whose_Query_Came_First(bool isScoped, string expected)
    {
        await using var app = await Application.Start(
            schema => schema.AddTypeExtension<KeepsForQueries>(),
            builder =>
            {
                builder.Services.AddSingleton<Gate>();
                if (isScoped) builder.Services.AddScoped<KeepsForQueries>();
            }
        );
        var gate = app.Services.GetRequiredService<Gate>();
        await using var alice = await Connection.Open(app, Application.Alice);
        await using var bob = await Connection.Open(app, Application.Bob);
        await alice.Subscribe("{ whoKeeps(wait: true) }");
        await gate.Reached.Task.WaitAsync(TimeSpan.FromSeconds(30), Application.Cancellation);
        await ( await bob.Execute("{ whoKeeps(wait: false) }") ).Answer("whoKeeps").Should().BeEqualTo(expected);
        await ( await app.Post(Application.Bob, "{ whoKeeps(wait: false) }") ).Answer("whoKeeps").Should().BeEqualTo(expected);
        gate.Open.SetResult();
        await ( await alice.Next() ).Answer("whoKeeps").Should().BeEqualTo("alice");
    }

    /// <summary>A resolver executes another operation with its own services, whose caller is the same user.</summary>
    [Test]
    public async Task Should_Have_The_User_In_An_Operation_That_A_Field_Executes()
    {
        await using var app = await Application.Start(schema => schema.AddTypeExtension<ExecutesAnother>());
        await using var alice = await Connection.Open(app, Application.Alice);
        const string inside = "alice alice, then alice";
        await ( await alice.Execute("{ whoInside }") ).Answer("whoInside").Should().BeEqualTo(inside);
        await ( await app.Post(Application.Alice, "{ whoInside }") ).Answer("whoInside").Should().BeEqualTo(inside);
    }

    /// <summary>A deferred field is resolved when the operation has answered already.</summary>
    [Test]
    public async Task Should_Have_The_User_In_A_Deferred_Field()
    {
        await using var app = await Application.Start(
            schema => schema.ModifyOptions(options => options.EnableDefer = true).AddTypeExtension<Defers>()
        );
        await using var alice = await Connection.Open(app, Application.Alice);
        await alice.Subscribe("{ slow { ... @defer { who whoInItsScope } } }");
        var answers = "";
        while (!answers.Contains("whoInItsScope", StringComparison.Ordinal)) answers += ( await alice.Next() ).ToJsonString();
        await answers.Should().Contain("\"who\":\"alice\"");
        await answers.Should().Contain("\"whoInItsScope\":\"alice\"");
    }
}

/// <summary>Lets a test hold a query while another runs.</summary>
public sealed class Gate
{
    public TaskCompletionSource Reached { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource Open { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}

[ExtendObjectType("Subscription")]
public sealed class KeepsForSubscriptions(ISender sender)
{
    [Subscribe(With = nameof(SubscribeToKept))]
    public async Task<News> Kept([EventMessage] string text, [ScopedState] string subscribedBy, CancellationToken cancellationToken) =>
        new($"{subscribedBy} subscribed, {await Sends.Who(sender, cancellationToken)}", text);

    public async ValueTask<ISourceStream<string>> SubscribeToKept([ScopedState] SetState<string> subscribedBy, ITopicEventReceiver events, Listeners listeners, CancellationToken cancellationToken)
    {
        subscribedBy(await Sends.Who(sender, cancellationToken));
        var stream = await events.SubscribeAsync<string>(nameof(News), cancellationToken);
        listeners.Add();
        return stream;
    }
}

[ExtendObjectType<News>]
public sealed class KeepsForNews(ISender sender)
{
    public Task<string> WhoKeeps(CancellationToken cancellationToken) => Sends.Who(sender, cancellationToken);

    [UseRequestScope]
    public Task<string> WhoKeepsInItsScope(CancellationToken cancellationToken) => Sends.Who(sender, cancellationToken);
}

[ExtendObjectType<Query>]
public sealed class KeepsForQueries(ISender sender)
{
    public async Task<string> WhoKeeps(bool wait, Gate gate, CancellationToken cancellationToken)
    {
        if (!wait) return await Sends.Who(sender, cancellationToken);
        gate.Reached.SetResult();
        await gate.Open.Task.WaitAsync(TimeSpan.FromSeconds(30), cancellationToken);
        return await Sends.Who(sender, cancellationToken);
    }
}

[ExtendObjectType<Query>]
public sealed class ExecutesAnother
{
    public async Task<string> WhoInside(IResolverContext context, ISender sender, CancellationToken cancellationToken)
    {
        var executor = await context.Service<IRequestExecutorProvider>().GetExecutorAsync(cancellationToken: cancellationToken);
        var result = await executor.ExecuteAsync(
            OperationRequestBuilder.New().SetDocument("{ whoAmI whoAmIInItsScope }").SetServices(context.Services).Build(),
            cancellationToken
        );
        var data = JsonNode.Parse(result.ToJson())!["data"]!;
        return $"{data["whoAmI"]} {data["whoAmIInItsScope"]}, then {await Sends.Who(sender, cancellationToken)}";
    }
}

[ExtendObjectType<Query>]
public sealed class Defers
{
    public Slow Slow() => new();
}

public sealed class Slow
{
    public async Task<string> Who(ISender sender, CancellationToken cancellationToken)
    {
        await Task.Delay(50, cancellationToken);
        return await Sends.Who(sender, cancellationToken);
    }

    [UseRequestScope]
    public async Task<string> WhoInItsScope(ISender sender, CancellationToken cancellationToken)
    {
        await Task.Delay(100, cancellationToken);
        return await Sends.Who(sender, cancellationToken);
    }
}
