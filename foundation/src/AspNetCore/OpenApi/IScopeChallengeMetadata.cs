namespace Rocket.Surgery.LaunchPad.AspNetCore.OpenApi;

/// <summary>
///     Endpoint metadata that says whether a caller who is refused for a missing scope is told which: a 403 with the scopes in
///     <c>WWW-Authenticate</c>, which the OpenAPI documents then describe.
/// </summary>
internal interface IScopeChallengeMetadata
{
    /// <summary>Whether the rules of the endpoint name a scope.</summary>
    bool NamesScopes { get; }
}
