using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using Microsoft.Extensions.Configuration;

namespace Showcase.MissionTool;

/// <summary>
///     The tool's own identity: a service account of the identity provider (Zitadel), which the AppHost makes and gives the roles of an
///     observer, a factory manager and a launch director. It signs in with OAuth's client credentials grant, and the services read its roles from the token
///     as they do a person's.
/// </summary>
/// <remarks>Where the identity provider is and who the tool is there comes from the configuration (Identity:Authority, :ProjectId, :ClientId, :ClientSecret).</remarks>
internal sealed class ServiceAccount(IHttpClientFactory clients, IConfiguration configuration, TimeProvider time)
{
    /// <summary>The name of the <see cref="HttpClient" /> that asks for the token.</summary>
    public const string ClientName = "identity";

    private readonly SemaphoreSlim _asking = new(1, 1);
    private string? _token;
    private DateTimeOffset _expiresAt;

    /// <summary>An access token, asked for once and again when it is at its end.</summary>
    public async ValueTask<string> GetTokenAsync(CancellationToken cancellationToken)
    {
        if (_token is { } token && _expiresAt > time.GetUtcNow()) return token;
        await _asking.WaitAsync(cancellationToken);
        try
        {
            if (_token is { } asked && _expiresAt > time.GetUtcNow()) return asked;

            var identity = configuration.GetSection("Identity");
            var authority = identity["Authority"] ?? throw new InvalidOperationException("The tool doesn't know where to sign in. The AppHost says so (Identity:Authority).");
            using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new(authority.TrimEnd('/') + "/"), "oauth/v2/token"))
            {
                Content = new FormUrlEncodedContent(
                    new Dictionary<string, string>
                    {
                        ["grant_type"] = "client_credentials",
                        // The token is for the showcase's project, which is the audience the services ask for, and has the account's roles there.
                        ["scope"] = $"openid urn:zitadel:iam:org:project:id:{identity["ProjectId"]}:aud urn:zitadel:iam:org:projects:roles",
                    }
                ),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue(
                "Basic",
                Convert.ToBase64String(Encoding.UTF8.GetBytes($"{Uri.EscapeDataString(identity["ClientId"] ?? "")}:{Uri.EscapeDataString(identity["ClientSecret"] ?? "")}"))
            );

            using var client = clients.CreateClient(ClientName);
            using var response = await client.SendAsync(request, cancellationToken);
            var text = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"The identity provider answered {(int)response.StatusCode} to the tool's sign-in.");

            using var answer = JsonDocument.Parse(text);
            _token = answer.RootElement.GetProperty("access_token").GetString() ?? throw new InvalidOperationException("The identity provider gave no access token.");
            var expiresIn = answer.RootElement.TryGetProperty("expires_in", out var seconds) && seconds.TryGetInt32(out var value) ? value : 300;
            _expiresAt = time.GetUtcNow().AddSeconds(expiresIn - 30);
            return _token;
        }
        finally
        {
            _asking.Release();
        }
    }
}

/// <summary>Sends the service account's token with a request. The launch site's generated client has an option for it; the factory's gRPC client gets this.</summary>
internal sealed class ServiceAccountHandler(ServiceAccount account) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await account.GetTokenAsync(cancellationToken));
        return await base.SendAsync(request, cancellationToken);
    }
}
