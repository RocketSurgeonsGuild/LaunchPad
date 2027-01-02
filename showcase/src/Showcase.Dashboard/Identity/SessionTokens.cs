using System.Text.Json;

using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;

using ZiggyCreatures.Caching.Fusion;

namespace Showcase.Dashboard.Identity;

/// <summary>The tokens of one sign-in.</summary>
/// <param name="AccessToken">What the three services accept.</param>
/// <param name="RefreshToken">What a new access token is asked with, when the identity provider gave one.</param>
/// <param name="IdToken">Who signed in, which the identity provider wants back at the sign-out.</param>
/// <param name="ExpiresAt">When the access token is no good any more.</param>
internal sealed record StoredTokens(string AccessToken, string? RefreshToken, string? IdToken, DateTimeOffset ExpiresAt);

/// <summary>
///     Keeps the tokens of every signed-in user on the server: the browser has a cookie that names its session and never a token. They are in
///     the cache the AppHost runs (Valkey, through FusionCache), encrypted with ASP.NET Core's data protection, so a second instance of the
///     dashboard finds them too. (It then needs the same data protection keys, which a real deployment keeps in one place.)
/// </summary>
internal sealed partial class SessionTokens(
    IFusionCache cache,
    IDataProtectionProvider dataProtection,
    IOptionsMonitor<OpenIdConnectOptions> signIn,
    TimeProvider time,
    ILogger<SessionTokens> logger
)
{
    /// <summary>How long a sign-in lasts: the cookie's time and the tokens' time in the cache.</summary>
    public static readonly TimeSpan SessionLength = TimeSpan.FromHours(8);

    // An access token this close to its end is replaced before it is used.
    private static readonly TimeSpan _refreshAhead = TimeSpan.FromMinutes(1);

    private readonly IDataProtector _protector = dataProtection.CreateProtector("Showcase.Dashboard.SessionTokens");
    private readonly SemaphoreSlim _refreshing = new(1, 1);

    public async Task StoreAsync(string sessionId, StoredTokens tokens, CancellationToken cancellationToken)
    {
        var text = _protector.Protect(JsonSerializer.Serialize(tokens, DashboardJsonContext.Default.StoredTokens));
        await cache.SetAsync(Key(sessionId), text, static options => options.SetDuration(SessionLength), cancellationToken);
    }

    public async Task RemoveAsync(string sessionId, CancellationToken cancellationToken) => await cache.RemoveAsync(Key(sessionId), token: cancellationToken);

    /// <summary>Whether the session still has tokens. One that lost them signs in again.</summary>
    public async Task<bool> ExistsAsync(string sessionId, CancellationToken cancellationToken) => await ReadAsync(sessionId, cancellationToken) is { };

    public async Task<string?> GetIdTokenAsync(string sessionId, CancellationToken cancellationToken) => ( await ReadAsync(sessionId, cancellationToken) )?.IdToken;

    /// <summary>The session's access token, a new one where the last is at its end. <see langword="null" /> when there is none to be had.</summary>
    public async Task<string?> GetAccessTokenAsync(string sessionId, CancellationToken cancellationToken)
    {
        if (await ReadAsync(sessionId, cancellationToken) is not { } tokens) return null;
        if (tokens.ExpiresAt - _refreshAhead > time.GetUtcNow()) return tokens.AccessToken;
        if (tokens.RefreshToken is null) return null;

        // One refresh at a time: the identity provider takes a refresh token once, and gives the next with the answer.
        await _refreshing.WaitAsync(cancellationToken);
        try
        {
            if (await ReadAsync(sessionId, cancellationToken) is not { } current) return null;
            if (current.ExpiresAt - _refreshAhead > time.GetUtcNow()) return current.AccessToken;
            if (current.RefreshToken is null) return null;
            if (await RefreshAsync(current, cancellationToken) is not { } refreshed)
            {
                await RemoveAsync(sessionId, cancellationToken);
                return null;
            }

            await StoreAsync(sessionId, refreshed, cancellationToken);
            return refreshed.AccessToken;
        }
        finally
        {
            _refreshing.Release();
        }
    }

    private static string Key(string sessionId) => $"dashboard:session:{sessionId}";

    private async Task<StoredTokens?> ReadAsync(string sessionId, CancellationToken cancellationToken)
    {
        var stored = await cache.TryGetAsync<string>(Key(sessionId), token: cancellationToken);
        if (!stored.HasValue || stored.Value is not { Length: > 0 } text) return null;
        try
        {
            return JsonSerializer.Deserialize(_protector.Unprotect(text), DashboardJsonContext.Default.StoredTokens);
        }
        catch (Exception exception) when (exception is System.Security.Cryptography.CryptographicException or JsonException)
        {
            // Written with keys this instance doesn't have: as good as none.
            LogUnreadable(logger, exception);
            return null;
        }
    }

    // OAuth's refresh token grant, at the token endpoint the identity provider names in its metadata.
    private async Task<StoredTokens?> RefreshAsync(StoredTokens tokens, CancellationToken cancellationToken)
    {
        var options = signIn.Get(OpenIdConnectDefaults.AuthenticationScheme);
        if (options.ConfigurationManager is null) return null;
        var configuration = await options.ConfigurationManager.GetConfigurationAsync(cancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Post, configuration.TokenEndpoint)
        {
            Content = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["grant_type"] = "refresh_token",
                    ["refresh_token"] = tokens.RefreshToken!,
                    ["client_id"] = options.ClientId ?? "",
                    ["client_secret"] = options.ClientSecret ?? "",
                }
            ),
        };
        using var response = await options.Backchannel.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            LogRefused(logger, (int)response.StatusCode);
            return null;
        }

        using var answer = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        var root = answer.RootElement;
        if (!root.TryGetProperty("access_token", out var accessToken) || accessToken.GetString() is not { Length: > 0 } access) return null;
        var expiresIn = root.TryGetProperty("expires_in", out var seconds) && seconds.TryGetInt32(out var value) ? value : 300;
        return new(
            access,
            root.TryGetProperty("refresh_token", out var refreshToken) ? refreshToken.GetString() ?? tokens.RefreshToken : tokens.RefreshToken,
            root.TryGetProperty("id_token", out var idToken) ? idToken.GetString() ?? tokens.IdToken : tokens.IdToken,
            time.GetUtcNow().AddSeconds(expiresIn)
        );
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The tokens of a session can't be read, so its user signs in again")]
    private static partial void LogUnreadable(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The identity provider answered {StatusCode} to a refresh, so the user signs in again")]
    private static partial void LogRefused(ILogger logger, int statusCode);
}
