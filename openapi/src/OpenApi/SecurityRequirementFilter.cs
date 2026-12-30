using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace Rocket.Surgery.LaunchPad.OpenApi;

/// <summary>
///     Says who may call each generated operation, as security requirements: one for each set of scopes that is enough, or one without a scope where
///     the caller only has to be signed in. The scopes come from the access rules of the operation's request, which its generated transformer leaves
///     on the operation.
/// </summary>
/// <remarks>
///     It runs after every other transformer, as an application usually declares its security schemes in a document transformer of its own. The
///     requirements name those of OAuth 2.0 and OpenID Connect where there are any, whose scopes these are, and else every one that is declared: a
///     caller may use any of them. An operation that names its authentication schemes has the declared ones of the same names. Where the document declares none it gets a bearer token, since a requirement of a scheme that isn't declared
///     would read as "no security".
/// </remarks>
internal sealed class SecurityRequirementFilter : IOpenApiDocumentTransformer
{
    /// <summary>
    ///     The key under which a generated transformer keeps who may call its operation, as <c>string[][]</c>: the sets of scopes, with an empty one
    ///     for a caller who has to be signed in, and none at all for an operation anyone may call. It isn't written.
    /// </summary>
    internal const string Access = "x-launchpad-access";

    /// <summary>The key under which it keeps the authentication schemes the operation names, as <c>string[]</c>.</summary>
    internal const string AuthenticationSchemes = "x-launchpad-schemes";

    private const string Bearer = "Bearer";

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        KeyValuePair<string, IOpenApiSecurityScheme>[]? schemes = null;
        // Up to OpenAPI 3.0 only OAuth 2.0 and OpenID Connect may list scopes.
        var listsScopes = context.ApplicationServices.GetRequiredService<IOptionsMonitor<OpenApiOptions>>().Get(context.DocumentName).OpenApiVersion > OpenApiSpecVersion.OpenApi3_0;
        foreach (var operation in document.Paths.SelectMany(static path => path.Value.Operations?.Values ?? Enumerable.Empty<OpenApiOperation>()))
        {
            // The application's own requirements stay.
            if (operation.Metadata?.TryGetValue(Access, out var access) is not true || access is not string[][] alternatives || operation.Security is [_, ..]) continue;
            if (alternatives is [])
            {
                // Without a list of its own the operation would have the requirements of the whole document.
                if (document.Security is [_, ..]) operation.Security = [];
                continue;
            }

            schemes ??= Schemes(document);
            // Its endpoint takes no other.
            var named = operation.Metadata.TryGetValue(AuthenticationSchemes, out var names) && names is string[] accepted
                ? document.Components!.SecuritySchemes!.Where(it => accepted.Contains(it.Key, StringComparer.OrdinalIgnoreCase)).OrderBy(static it => it.Key, StringComparer.Ordinal).ToArray()
                : [];
            operation.Security = [];
            foreach (var (name, scheme) in named is [] ? schemes : named)
            {
                foreach (var scopes in listsScopes || HasScopes(scheme) ? alternatives : [[]])
                {
                    operation.Security.Add(new() { [new(name, document)] = [.. scopes] });
                }
            }
        }

        return Task.CompletedTask;
    }

    private static KeyValuePair<string, IOpenApiSecurityScheme>[] Schemes(OpenApiDocument document)
    {
        document.Components ??= new();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>(StringComparer.Ordinal);
        var declared = document.Components.SecuritySchemes;
        if (declared.Count == 0) document.AddComponent<IOpenApiSecurityScheme>(Bearer, new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", Description = "A bearer token." });
        var ordered = declared.OrderBy(static it => it.Key, StringComparer.Ordinal).ToArray();
        return ordered.Any(static it => HasScopes(it.Value)) ? [.. ordered.Where(static it => HasScopes(it.Value))] : ordered;
    }

    private static bool HasScopes(IOpenApiSecurityScheme scheme) => scheme.Type is SecuritySchemeType.OAuth2 or SecuritySchemeType.OpenIdConnect;
}
