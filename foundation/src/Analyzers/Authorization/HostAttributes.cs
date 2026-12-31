using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Authorization;

/// <summary>What an attribute on a host's class would do, if the host's transport read it.</summary>
internal enum IgnoredAttribute
{
    /// <summary>The transport reads the attribute, or nobody would miss it.</summary>
    None,

    /// <summary>It keeps callers out.</summary>
    Authorization,

    /// <summary>It answers one host name only.</summary>
    HostName,

    /// <summary>It lets everyone in.</summary>
    Anonymous,

    /// <summary>It names the CORS policy.</summary>
    Cors,

    /// <summary>It turns CORS off.</summary>
    NoCors,

    /// <summary>It names the rate limiting policy.</summary>
    RateLimiting,

    /// <summary>It turns rate limiting off.</summary>
    NoRateLimiting,

    /// <summary>It asks for an antiforgery token.</summary>
    Antiforgery,
}

/// <summary>
///     Which attributes on a host's class say who may call it, from where or how often, and which of those its transport reads. Operation hosts
///     (LPAD1058) and event hosts (LPAD4011) go by the same rules.
/// </summary>
internal static class HostAttributes
{
    private const string Mvc = "Microsoft.AspNetCore.Mvc.";
    private const string Filters = Mvc + "Filters.";

    // What an endpoint carries as metadata, which ASP.NET Core's middleware reads: [Authorize] and an application's own attribute that derives
    // from it or is a requirement itself, and the scopes of Microsoft.Identity.Web.
    private static readonly string[] AuthorizationMetadata =
        [KnownNames.AuthorizeData, KnownNames.AuthorizationRequirementData, KnownNames.RequiredScopeMetadata, KnownNames.RequiredScopeOrAppPermissionMetadata];

    // MVC's filters that can turn a caller away. A filter attribute can make another one that does (TypeFilterAttribute). IFilterMetadata alone
    // says nothing, as attributes that only describe an action have it.
    private static readonly string[] MvcFilters =
    [
        Filters + "IAuthorizationFilter", Filters + "IAsyncAuthorizationFilter", Filters + "IFilterFactory",
        Filters + "IActionFilter", Filters + "IAsyncActionFilter", Filters + "IResourceFilter", Filters + "IAsyncResourceFilter",
    ];

    // What a gateway in front of a GraphQL server reads from its schema. They are descriptor attributes, with no interface that says so.
    private static readonly HashSet<string> CompositeSchema =
    [
        "HotChocolate.Types.Composite.AuthenticatedAttribute", "HotChocolate.Types.Composite.PolicyAttribute", "HotChocolate.Types.Composite.RequiresScopesAttribute",
    ];

    private const string Cors = "Microsoft.AspNetCore.Cors.Infrastructure.";
    private const string RateLimiting = "Microsoft.AspNetCore.RateLimiting.";

    // MVC's own filters that check the token, and don't have the metadata of [RequireAntiforgeryToken].
    private static readonly HashSet<string> AntiforgeryFilters = [Mvc + "ValidateAntiForgeryTokenAttribute", Mvc + "AutoValidateAntiforgeryTokenAttribute"];

    // MVC's own filters that are about the request or the response and not about the caller. The limits on a request's size are metadata too,
    // which a gRPC service's endpoints have. Asp.Versioning's only writes headers.
    private static readonly HashSet<string> NotAboutTheCaller =
    [
        Mvc + "RequestSizeLimitAttribute", Mvc + "DisableRequestSizeLimitAttribute", Mvc + "RequestFormLimitsAttribute", Mvc + "ResponseCacheAttribute",
        Mvc + "ConsumesAttribute", Mvc + "FormatFilterAttribute", Mvc + "SkipStatusCodePagesAttribute", Mvc + "ViewFeatures.SaveTempDataAttribute",
        "Asp.Versioning.ReportApiVersionsAttribute",
    ];

    /// <summary>
    ///     What an attribute on a host's class would do and doesn't, as the transport never reads it. ASP.NET Core puts the attributes of a
    ///     controller's and a gRPC service's class on their endpoints, and MVC runs its filters for a controller only. HotChocolate reads its own
    ///     attributes. A Minimal API has no class to read any from.
    /// </summary>
    public static IgnoredAttribute Ignored(AttributeData data, HostKind kind)
    {
        // No server is generated for an unknown kind (LPAD1017).
        if (data.AttributeClass is not { } attribute || kind is HostKind.Unknown) return IgnoredAttribute.None;
        var interfaces = attribute.AllInterfaces.Select(i => i.MetadataName()).ToArray();
        var readsMetadata = kind is HostKind.Controller or HostKind.GrpcService or HostKind.GrpcProtoService;
        var readsHotChocolate = kind is HostKind.GraphQLMutation or HostKind.GraphQLQuery;

        // ASP.NET Core's middleware checks the token and leaves it to who handles the request to turn a wrong one away, which only MVC does.
        if (AsksForToken(data, interfaces)) return kind is HostKind.Controller ? IgnoredAttribute.None : IgnoredAttribute.Antiforgery;

        var isFilter = kind is not HostKind.Controller && interfaces.Any(MvcFilters.Contains) && !NotAboutTheCaller.Contains(attribute.MetadataName());
        var isHotChocolate = !readsHotChocolate
         && ( CompositeSchema.Contains(attribute.MetadataName()) || attribute.Is(KnownNames.GraphQLAuthorizeAttribute) || attribute.InheritsFrom(KnownNames.GraphQLAuthorizeAttribute) );
        return isFilter || isHotChocolate ? IgnoredAttribute.Authorization
            : readsMetadata ? IgnoredAttribute.None
            : interfaces.Any(AuthorizationMetadata.Contains) ? IgnoredAttribute.Authorization
            : interfaces.Contains(KnownNames.HostMetadata) ? IgnoredAttribute.HostName
            : interfaces.Contains(KnownNames.AllowAnonymous) ? IgnoredAttribute.Anonymous
            : interfaces.Contains(Cors + "IEnableCorsAttribute") || interfaces.Contains(Cors + "ICorsPolicyMetadata") ? IgnoredAttribute.Cors
            : interfaces.Contains(Cors + "IDisableCorsAttribute") ? IgnoredAttribute.NoCors
            // Sealed, and the middleware looks for the classes themselves.
            : attribute.Is(RateLimiting + "EnableRateLimitingAttribute") ? IgnoredAttribute.RateLimiting
            : attribute.Is(RateLimiting + "DisableRateLimitingAttribute") ? IgnoredAttribute.NoRateLimiting
            : IgnoredAttribute.None;
    }

    // [RequireAntiforgeryToken(false)] asks for nothing, which is what a host that ignores it does.
    private static bool AsksForToken(AttributeData data, string[] interfaces) =>
        AntiforgeryFilters.Contains(data.AttributeClass!.MetadataName())
     || interfaces.Contains("Microsoft.AspNetCore.Antiforgery.IAntiforgeryMetadata") && data.ConstructorArguments is not [{ Value: false }];

    /// <summary>Whether a class has the attributes of the class it derives from, as the attribute's <c>[AttributeUsage]</c> says.</summary>
    public static bool IsInherited(INamedTypeSymbol attribute)
    {
        for (var current = attribute; current is { }; current = current.BaseType)
        {
            if (current.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is("System.AttributeUsageAttribute")) is not { } usage) continue;
            return usage.NamedArguments.FirstOrDefault(a => a.Key == "Inherited").Value.Value is not false;
        }

        return true;
    }
}
