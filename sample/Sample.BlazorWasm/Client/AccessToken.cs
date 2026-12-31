namespace Sample.BlazorWasm.Client;

/// <summary>
///     The token the client sends to Sample.Minimal, which <c>dotnet user-jwts</c> makes and the user pastes into the page. A real application
///     gets it from its identity provider. It is held in memory only: storage of the browser would give it to any script on the page.
/// </summary>
internal sealed class AccessToken
{
    /// <summary>The token, or <see langword="null" /> while nobody is signed in.</summary>
    public string? Value { get; private set; }

    /// <summary>Has every call from now on send <paramref name="value" />, or no token where it is blank.</summary>
    public void Use(string? value) => Value = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

internal static class AccessTokenExtensions
{
    /// <summary>
    ///     Has <see cref="IRocketsClient" /> send the token, and only to its own address. It is an option of that client and not a handler for all of
    ///     them: OpenTelemetry's exporter takes its clients from the same factory, and would send the user's token to the collector.
    /// </summary>
    public static IServiceCollection AddAccessToken(this IServiceCollection services) =>
        services
           .AddSingleton<AccessToken>()
           .Configure<RocketsClientOptions>(
                static options =>
                {
                    options.Authentication = RocketsClientAuthentication.Bearer;
                    // without a token the server gets an empty one, which it takes for nobody
                    options.TokenProvider = static (services, _) => new(services.GetRequiredService<AccessToken>().Value ?? "");
                }
            );
}
