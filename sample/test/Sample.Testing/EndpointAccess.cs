using System.Net;
using System.Text;

using Alba;

using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;

namespace Sample.Testing;

/// <summary>Calls every endpoint of an application, for the test that none answers a caller who may not call it.</summary>
public static class EndpointAccess
{
    /// <summary>What each endpoint answers <paramref name="client" />, as <c>GET /v1/rockets</c> and its status.</summary>
    public static async Task<IReadOnlyDictionary<string, HttpStatusCode>> CallAll(this IAlbaHost app, HttpClient client, CancellationToken cancellationToken)
    {
        var answers = new SortedDictionary<string, HttpStatusCode>(StringComparer.Ordinal);
        foreach (var endpoint in app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>())
        {
            var route = '/' + endpoint.RoutePattern.RawText?.TrimStart('/');
            foreach (var method in endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["GET"])
            {
                using var request = new HttpRequestMessage(new(method), Path(endpoint));
                if (method is "POST" or "PUT" or "PATCH") request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                answers[$"{method} {route}"] = response.StatusCode;
            }
        }

        return answers;
    }

    /// <summary>The path of an endpoint with an ID for each of its parameters.</summary>
    private static string Path(RouteEndpoint endpoint) =>
        '/' + string.Join('/', endpoint.RoutePattern.PathSegments.Select(static segment => string.Concat(segment.Parts.Select(Part))));

    private static string Part(RoutePatternPart part) =>
        part switch
        {
            RoutePatternLiteralPart literal => literal.Content,
            RoutePatternSeparatorPart separator => separator.Content,
            _ => "0198a000-0000-7000-8000-000000000001",
        };
}
