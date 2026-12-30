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
    private static async Task<TResponse> Send<TResponse>(IServiceProvider services, IRequest<TResponse> request, string? user)
    {
        await using var scope = services.CreateAsyncScope();
        var http = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        if (user is not null) http.User = new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, user),], "Test"));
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

        var alice = await Send(services, new LaunchRocket.Request("Falcon") { Key = "launch-1" }, "alice");
        var bob = await Send(services, new LaunchRocket.Request("Falcon") { Key = "launch-1" }, "bob");

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
        await ( bob.Value as Launch ).Should().NotBeEqualTo(alice.Value as Launch);
    }

    [Test]
    public async Task Should_Replay_The_Response_To_The_Same_User()
    {
        await using var services = await Services();

        var first = await Send(services, new LaunchRocket.Request("Falcon") { Key = "launch-2" }, "alice");
        var second = await Send(services, new LaunchRocket.Request("Falcon") { Key = "launch-2" }, "alice");

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
        await ( second.Value as Launch ).Should().BeEqualTo(first.Value as Launch);
    }

    [Test]
    public async Task Should_Scope_An_Anonymous_Request_To_The_Operation_Alone()
    {
        await using var services = await Services();

        var first = await Send(services, new LaunchRocket.Request("Falcon") { Key = "launch-3" }, null);
        var second = await Send(services, new LaunchRocket.Request("Falcon") { Key = "launch-3" }, null);
        var alice = await Send(services, new LaunchRocket.Request("Falcon") { Key = "launch-3" }, "alice");

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
        await ( second.Value as Launch ).Should().BeEqualTo(first.Value as Launch);
        await ( alice.Value as Launch ).Should().NotBeEqualTo(first.Value as Launch);
    }

    [Test]
    public async Task Should_Keep_A_User_Whose_Id_Has_A_Colon_Apart_From_Another()
    {
        await using var services = await Services();

        await Send(services, new LaunchRocket.Request("Falcon") { Key = "b:c" }, "a");
        await Send(services, new LaunchRocket.Request("Falcon") { Key = "c" }, "a:b");

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
    }

    [Test]
    public async Task Should_Use_The_Applications_Own_Scope_Instead_Of_The_User()
    {
        // Both users belong to one tenant, and the application scopes keys to the tenant.
        await using var services = await Services(s => s.AddSingleton<IIdempotencyScope>(new TenantScope("rockets-inc")));

        var alice = await Send(services, new LaunchRocket.Request("Falcon") { Key = "launch-4" }, "alice");
        var bob = await Send(services, new LaunchRocket.Request("Falcon") { Key = "launch-4" }, "bob");

        await services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
        await ( bob.Value as Launch ).Should().BeEqualTo(alice.Value as Launch);
    }

    private sealed class TenantScope(string tenant) : IIdempotencyScope
    {
        public string? GetScope() => tenant;
    }
}
