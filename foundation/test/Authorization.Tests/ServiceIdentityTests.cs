using System.Security.Claims;

using Keryx;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Authorization.Tests;

/// <summary>Work without a user is refused, unless the code that opened its service scope says which service it is.</summary>
public class ServiceIdentityTests
{
    private static readonly ServiceIdentity Watcher = new("launch-watcher", "rockets:read", "rockets:write");

    private static async Task<object> Send(IServiceProvider services, IRequest<Result> request) =>
        ( await services.GetRequiredService<ISender>().Send(request, TestContext.Current!.Execution.CancellationToken) ).Value!;

    [Test]
    public async Task Should_Send_Requests_As_The_Service_A_Scope_Was_Opened_With()
    {
        await using var application = await Application.Create();
        var scopes = application.Services.GetRequiredService<IServiceScopeFactory>();
        await using (var scope = scopes.CreateAsyncScope(Watcher))
        {
            await ( await Send(scope.ServiceProvider, new NeedsTwoScopes.Request()) is Launch ).Should().BeTrue();
            await ( await Send(scope.ServiceProvider, new NeedsSignIn.Request()) is Launch ).Should().BeTrue();
            await ( await Send(scope.ServiceProvider, new Stacked.Request()) is Forbidden ).Should().BeTrue();
            await ( await scope.ServiceProvider.GetRequiredService<ISender>().Send(new Open.Request()) ).Should().BeEqualTo("launch-watcher");
        }

        using (var scope = scopes.CreateScope(new ServiceIdentity("cleaner")))
        {
            await ( await Send(scope.ServiceProvider, new NeedsSignIn.Request()) is Launch ).Should().BeTrue();
            await ( await Send(scope.ServiceProvider, new NeedsScope.Request()) is Forbidden ).Should().BeTrue();
        }
    }

    // As in a worker, where nothing else says who the caller is.
    [Test]
    public async Task Should_Tell_A_Service_That_Asks_Who_The_Scope_Was_Opened_For()
    {
        await using var application = await Application.Create(services => services.Remove(services.Last(it => it.ServiceType == typeof(ICallerProvider))));
        var scopes = application.Services.GetRequiredService<IServiceScopeFactory>();
        AsyncServiceScope[] opened = [scopes.CreateAsyncScope(Watcher), scopes.CreateAsyncScope(), application.Services.CreateAsyncScope()];
        // The third is that of a received event.
        var message = new OnLaunchScrubbed.Message(Writes: false);
        opened[2].ServiceProvider.GetRequiredService<Deliveries>().Delivered = message;
        await opened[2].ServiceProvider.GetRequiredService<ISender>().Send(message);

        await ( await Name(opened[0]) ).Should().BeEqualTo("launch-watcher");
        await ( await Name(opened[1]) ).Should().BeNull();
        await ( await Name(opened[2]) ).Should().BeEqualTo("scrubber");
        await ( await Send(opened[0].ServiceProvider, new NeedsScope.Request()) is Launch ).Should().BeTrue();
        await ( await Send(opened[1].ServiceProvider, new NeedsScope.Request()) is Unauthorized ).Should().BeTrue();

        var provider = opened[0].ServiceProvider.GetRequiredService<ICallerProvider>();
        foreach (var scope in opened) await scope.DisposeAsync();
        await ( await provider.GetCallerAsync(CancellationToken.None) ).Should().BeNull();

        static async Task<string?> Name(AsyncServiceScope scope) => ( await scope.ServiceProvider.GetRequiredService<ICallerProvider>().GetCallerAsync(CancellationToken.None) )?.Identity?.Name;
    }

    [Test]
    public async Task Should_Refuse_A_Request_Without_A_User_Beside_A_Scope_With_An_Identity()
    {
        await using var application = await Application.Create();
        var scopes = application.Services.GetRequiredService<IServiceScopeFactory>();
        await using var service = scopes.CreateAsyncScope(Watcher);
        await ( await Send(service.ServiceProvider, new NeedsScope.Request()) is Launch ).Should().BeTrue();

        await using var other = scopes.CreateAsyncScope();
        await ( await Send(other.ServiceProvider, new NeedsScope.Request()) is Unauthorized ).Should().BeTrue();
        await ( await other.ServiceProvider.GetRequiredService<ISender>().Send(new Open.Request()) ).Should().BeEqualTo("nobody");
    }

    [Test]
    public async Task Should_Not_Give_The_Identity_To_A_Scope_Opened_Within_Its_Own()
    {
        await using var application = await Application.Create();
        await using var scope = application.Services.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope(Watcher);
        // The handler runs as the service, and what it sends in a scope of its own doesn't.
        await ( await Send(scope.ServiceProvider, new SendsGuardedRequestInNewScope.Request()) is Unauthorized ).Should().BeTrue();

        await using var inner = scope.ServiceProvider.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope();
        await ( await Send(inner.ServiceProvider, new NeedsScope.Request()) is Unauthorized ).Should().BeTrue();

        // It is handed on only by saying so.
        await using var given = scope.ServiceProvider.GetRequiredService<IServiceScopeFactory>().CreateAsyncScopeWithCallerOf(scope.ServiceProvider);
        await ( await Send(given.ServiceProvider, new NeedsScope.Request()) is Launch ).Should().BeTrue();
    }

    [Test]
    public async Task Should_End_With_Its_Scope()
    {
        await using var application = await Application.Create();
        var scope = application.Services.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope(Watcher);
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        await ( ( await sender.Send(new NeedsScope.Request()) ).Value is Launch ).Should().BeTrue();
        await ( await sender.Send(new Open.Request()) ).Should().BeEqualTo("launch-watcher");
        await scope.DisposeAsync();

        // The same mediator goes on working, without the identity.
        await ( ( await sender.Send(new NeedsScope.Request()) ).Value is Unauthorized ).Should().BeTrue();
        await ( await sender.Send(new Open.Request()) ).Should().BeEqualTo("nobody");
    }

    [Test]
    public async Task Should_Come_Before_The_Caller_The_Application_Knows_And_Stay()
    {
        await using var application = await Application.Create();
        await using var scope = application.Services.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope(new ServiceIdentity("cleaner"));
        scope.ServiceProvider.GetRequiredService<ScopeCaller>().User = Callers.WithScopes("rockets:write");
        await ( await Send(scope.ServiceProvider, new NeedsScope.Request()) is Forbidden ).Should().BeTrue();

        // Nothing puts somebody else in its place, and nothing adds to it.
        var guard = scope.ServiceProvider.GetRequiredService<AccessGuard>();
        await guard.TryGive(_ => new(Callers.WithScopes("rockets:write"))).Should().BeFalse();
        ( await guard.CallerAsync(CancellationToken.None) )!.AddIdentity(Callers.Identity("mallory", ("scope", "rockets:write")));
        await ( await Send(scope.ServiceProvider, new NeedsScope.Request()) is Forbidden ).Should().BeTrue();
    }

    [Test]
    public async Task Should_Meet_Policies_With_Its_Claims_And_Get_No_Scope_From_A_Role()
    {
        await using var application = await Application.Create(
            services => services.Configure<AccessRuleOptions>(options => options.RoleScopes.Add("Rockets.Operator", "rockets:write"))
        );
        var scopes = application.Services.GetRequiredService<IServiceScopeFactory>();
        await using var plain = scopes.CreateAsyncScope(new ServiceIdentity("board"));
        await ( await Send(plain.ServiceProvider, new NeedsPolicy.Request()) is Forbidden ).Should().BeTrue();

        await using var crew = scopes.CreateAsyncScope(new ServiceIdentity("board") { Claims = [new("crew", "yes"), new(ClaimTypes.Role, "Rockets.Operator")] });
        await ( await Send(crew.ServiceProvider, new NeedsPolicy.Request()) is Launch ).Should().BeTrue();
        await ( await Send(crew.ServiceProvider, new NeedsScope.Request()) is Forbidden ).Should().BeTrue();
    }

    [Test]
    public async Task Should_Say_In_The_Log_That_It_Is_A_Service()
    {
        await using var application = await Application.Create();
        await using var scope = application.Services.GetRequiredService<IServiceScopeFactory>()
                                           .CreateAsyncScope(new ServiceIdentity("cleaner") { Claims = [new(ClaimTypes.NameIdentifier, "alice-id")] });
        await Send(scope.ServiceProvider, new NeedsScope.Request());
        await application.Log.Messages.Single().Text.Should().Contain(" from service:cleaner because of ");
    }

    [Test]
    public async Task Should_Not_Be_Made_Without_A_Name_Or_With_A_Scope_That_Can_Not_Exist()
    {
        await Assert.That(() => new ServiceIdentity(" ")).Throws<ArgumentException>();
        await Assert.That(() => new ServiceIdentity("cleaner", "")).Throws<ArgumentException>();
        await Assert.That(() => new ServiceIdentity("cleaner", "rockets:read rockets:write")).Throws<ArgumentException>();
        // Scopes that the identity's own list doesn't show.
        await Assert.That(() => new ServiceIdentity("cleaner") { Claims = [new("scp", "rockets:write")] }).Throws<ArgumentException>();
    }
}
