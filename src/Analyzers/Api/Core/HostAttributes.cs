using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

/// <summary>What an attribute on a host's class would do, if the host's transport read it.</summary>
internal enum IgnoredAttribute
{
    /// <summary>The transport reads the attribute, or it doesn't say who may call.</summary>
    None,

    /// <summary>It keeps callers out.</summary>
    Authorization,

    /// <summary>It answers one host name only.</summary>
    HostName,

    /// <summary>It lets everyone in.</summary>
    Anonymous,
}

/// <summary>
///     Which attributes on a host's class say who may call it, and which of those its transport reads. Operation hosts (LPAD1058) and event
///     hosts (LPAD4011) go by the same rules.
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
    public static IgnoredAttribute Ignored(INamedTypeSymbol? attribute, HostKind kind)
    {
        // No server is generated for an unknown kind (LPAD1017).
        if (attribute is null || kind is HostKind.Unknown) return IgnoredAttribute.None;
        var interfaces = attribute.AllInterfaces.Select(i => i.MetadataName()).ToArray();
        var readsMetadata = kind is HostKind.Controller or HostKind.GrpcService or HostKind.GrpcProtoService;
        var readsHotChocolate = kind is HostKind.GraphQLMutation or HostKind.GraphQLQuery;

        if (kind is not HostKind.Controller && interfaces.Any(MvcFilters.Contains) && !NotAboutTheCaller.Contains(attribute.MetadataName())) return IgnoredAttribute.Authorization;
        if (!readsHotChocolate && CompositeSchema.Contains(attribute.MetadataName())) return IgnoredAttribute.Authorization;
        if (!readsHotChocolate && ( attribute.Is(KnownNames.GraphQLAuthorizeAttribute) || attribute.InheritsFrom(KnownNames.GraphQLAuthorizeAttribute) )) return IgnoredAttribute.Authorization;
        return readsMetadata
            ?  IgnoredAttribute.None 
            :  interfaces.Any(AuthorizationMetadata.Contains) ? IgnoredAttribute.Authorization
            : interfaces.Contains(KnownNames.HostMetadata) ? IgnoredAttribute.HostName
            : interfaces.Contains(KnownNames.AllowAnonymous) ? IgnoredAttribute.Anonymous
            : IgnoredAttribute.None;
    }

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
