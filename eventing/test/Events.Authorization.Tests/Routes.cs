using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Events.Authorization.Tests;

/// <summary>Where the hosts are served.</summary>
internal static class Routes
{
    /// <summary>The route of the application that ends with this one.</summary>
    public static async Task<string> Of(WebApplication app, string end)
    {
        var routes = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().Select(endpoint => $"/{endpoint.RoutePattern.RawText!.TrimStart('/')}").ToArray();
        var found = routes.Where(route => route.EndsWith(end, StringComparison.Ordinal)).ToArray();
        await string.Join(", ", found.Length == 1 ? [] : routes).Should().BeEqualTo("");
        return found[0];
    }
}
