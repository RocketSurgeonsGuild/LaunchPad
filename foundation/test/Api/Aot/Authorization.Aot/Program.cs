using System.Security.Claims;
using Authorization.Aot;
using Keryx;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddScoped<Caller>();
builder.Services.AddScoped<ICallerProvider>(provider => provider.GetRequiredService<Caller>());
builder.Services.Configure<AuthorizationOptions>(options => options.AddPolicy("Crew", policy => policy.RequireClaim("crew")));
var host = await builder.ConfigureDovetail();
// The self test runs here.
await host.StartAsync();

var wrong = 0;
await Expect("a caller without the scope", new Launch.Request(), User("scope", "rockets:read"), "Forbidden");
await Expect("a caller with the scope", new Launch.Request(), User("scope", "rockets:write"), "launched");
await Expect("nobody", new Launch.Request(), null, "Unauthorized");
await Expect("the rule of a base class", new LaunchTwice.Request(), User("scope", "rockets:write"), "Forbidden");
await Expect("the rules of both", new LaunchTwice.Request(), User("scope", "rockets:write rockets:twice"), "launched");
await Expect("no rule", new Forgotten.Request(), User("scope", "rockets:write"), "Forbidden");
await Expect("an attribute of the application's own", new Foreign.Request(), User("scope", "rockets:write"), "Forbidden");
await Expect("a rule on the class around the request", new Misplaced.Request(), User("scope", "rockets:write"), "Forbidden");
await Expect("an open base class", new NotOpen.Request(), null, "Forbidden");
await Expect("a policy", new Board.Request(), User("crew", "yes"), "launched");
await Expect("a policy the caller doesn't meet", new Board.Request(), User("scope", "rockets:write"), "Forbidden");
await ExpectOf("a struct answered with an int?", sender => sender.Send(new Count.Request()), null, "NotAuthenticatedException");
await ExpectOf("the same, open to the caller", sender => sender.Send(new Count.Request()), User("scope", "rockets:write"), "1");
await ExpectOf("a request with no response", async sender => { await sender.Send(new Scrub.Request()); return "scrubbed"; }, User("scope", "rockets:write"), "NotAuthorizedException");
await ExpectOf("a stream", async sender => { await foreach (var item in sender.Stream(new Watch.Request())) return item; return "nothing"; }, null, "NotAuthenticatedException");
await ExpectOfService("a service identity", new("launcher", "rockets:write"), "launched");
await ExpectOfService("a service identity without the scope", new("watcher", "rockets:read"), "Forbidden");
await host.StopAsync();
return wrong;

static ClaimsPrincipal User(string claim, string value) => new(new ClaimsIdentity([new(claim, value)], "Test"));

Task Expect(string what, IRequest<Answer> request, ClaimsPrincipal? user, string expected) =>
    ExpectOf(what, async sender => ( await sender.Send(request) ).Value switch { Unauthorized => "Unauthorized", Forbidden => "Forbidden", var value => value }, user, expected);

async Task ExpectOfService(string what, ServiceIdentity service, string expected)
{
    await using var scope = host.Services.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope(service);
    var answer = ( await scope.ServiceProvider.GetRequiredService<ISender>().Send(new Launch.Request()) ).Value switch
    {
        Unauthorized => "Unauthorized",
        Forbidden => "Forbidden",
        var value => $"{value}",
    };
    Report(what, answer, expected);
}

async Task ExpectOf<T>(string what, Func<ISender, ValueTask<T>> send, ClaimsPrincipal? user, string expected)
{
    await using var scope = host.Services.CreateAsyncScope();
    scope.ServiceProvider.GetRequiredService<Caller>().User = user;
    string answer;
    try
    {
        answer = $"{await send(scope.ServiceProvider.GetRequiredService<ISender>())}";
    }
    catch (ProblemDetailsException e)
    {
        answer = e.GetType().Name;
    }

    Report(what, answer, expected);
}

void Report(string what, string answer, string expected)
{
    Console.WriteLine($"{( answer == expected ? "ok" : "WRONG" )}: {what}: {answer}");
    if (answer != expected) wrong++;
}

namespace Authorization.Aot
{
    internal sealed class Caller : ICallerProvider
    {
        public ClaimsPrincipal? User { get; set; }
        public ValueTask<ClaimsPrincipal?> GetCallerAsync(CancellationToken cancellationToken) => new(User);
    }

    internal readonly union Answer(string, Unauthorized, Forbidden);

    /// <summary>An attribute of the application's own, which the mediator can't check.</summary>
    [AttributeUsage(AttributeTargets.Class)]
    internal sealed class RequireTenantAttribute : Attribute, IAuthorizationRequirementData
    {
        public IEnumerable<IAuthorizationRequirement> GetRequirements() => [];
    }

    [RequireScope("rockets:write")]
    internal abstract record GuardedRequest;

    [AllowAnonymousRequest]
    internal abstract record OpenRequest;

    internal static partial class Launch
    {
        [RequireScope("rockets:write")]
        public sealed record Request : IRequest<Answer>;

        private static Answer Handle(Request request) => "launched";
    }

    internal static partial class LaunchTwice
    {
        [RequireScope("rockets:twice")]
        public sealed record Request : GuardedRequest, IRequest<Answer>;

        private static Answer Handle(Request request) => "launched";
    }

    internal static partial class Forgotten
    {
        public sealed record Request : IRequest<Answer>;

        private static Answer Handle(Request request) => "launched";
    }

    internal static partial class Foreign
    {
        [RequireSignedIn, RequireTenant]
        public sealed record Request : IRequest<Answer>;

        private static Answer Handle(Request request) => "launched";
    }

    [RequireScope("rockets:write")]
    internal static partial class Misplaced
    {
        [AllowAnonymousRequest]
        public sealed record Request : IRequest<Answer>;

        private static Answer Handle(Request request) => "launched";
    }

    internal static partial class NotOpen
    {
        public sealed record Request : OpenRequest, IRequest<Answer>;

        private static Answer Handle(Request request) => "launched";
    }

    internal static partial class Board
    {
        [RequirePolicy("Crew")]
        public sealed record Request : IRequest<Answer>;

        private static Answer Handle(Request request) => "launched";
    }

    internal static partial class Count
    {
        [RequireSignedIn]
        public readonly record struct Request : IRequest<int?>;

        private static int? Handle(Request request) => 1;
    }

    internal static partial class Scrub
    {
        [RequireScope("launches:write")]
        public sealed record Request : IRequest;

        private static void Handle(Request request) { }
    }

    internal static partial class Watch
    {
        [RequireSignedIn]
        public sealed record Request : IStreamRequest<string>;

        private static async IAsyncEnumerable<string> Handle(Request request)
        {
            await Task.Yield();
            yield return "launched";
        }
    }
}
