using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

internal enum HostKind
{
    Unknown,
    MinimalApi,
    Controller,
    GrpcService,

    /// <summary>A proto-first gRPC service: the host derives the service base Grpc.Tools generated from a <c>.proto</c>.</summary>
    GrpcProtoService,
    GraphQLQuery,
    GraphQLMutation,
}

internal static class KnownNames
{
    public const string Namespace = "Rocket.Surgery.LaunchPad.Api";
    public const string OperationAttribute = Namespace + ".OperationAttribute`1";
    public const string CreatesAttribute = Namespace + ".CreatesAttribute";
    public const string CreatesGenericAttribute = Namespace + ".CreatesAttribute`1";
    public const string StartsAttribute = Namespace + ".StartsAttribute";
    public const string StartsGenericAttribute = Namespace + ".StartsAttribute`1";
    public const string RetryAfterAttribute = Namespace + ".RetryAfterAttribute";
    public const string CursorPage = "Rocket.Surgery.LaunchPad.Foundation.CursorPage`1";
    public const string OffsetPage = "Rocket.Surgery.LaunchPad.Foundation.OffsetPage`1";
    public const string CursorPageRequest = "Rocket.Surgery.LaunchPad.Foundation.ICursorPageRequest";
    public const string OffsetPageRequest = "Rocket.Surgery.LaunchPad.Foundation.IOffsetPageRequest";
    public const string OperationHostAttribute = Namespace + ".OperationHostAttribute";
    public const string ApiOperationAttribute = Namespace + ".ApiOperationAttribute";
    public const string ApiRouteAttribute = Namespace + ".ApiRouteAttribute";
    public const string ApiQueryAttribute = Namespace + ".ApiQueryAttribute";
    public const string ApiHeaderAttribute = Namespace + ".ApiHeaderAttribute";
    public const string ApiBodyAttribute = Namespace + ".ApiBodyAttribute";
    public const string ApiServiceAttribute = Namespace + ".ApiServiceAttribute";
    public const string ApiIgnoreAttribute = Namespace + ".ApiIgnoreAttribute";
    public const string ApiErrorAttribute = Namespace + ".ApiErrorAttribute";
    public const string IfMatchAttribute = Namespace + ".IfMatchAttribute";
    public const string ETagAttribute = Namespace + ".ETagAttribute";
    public const string ObsoleteAttribute = "System.ObsoleteAttribute";
    public const string IdempotencyKeyAttribute = Namespace + ".IdempotencyKeyAttribute";

    public const string ControllerBase = "Microsoft.AspNetCore.Mvc.ControllerBase";
    public const string EndpointRouteBuilder = "Microsoft.AspNetCore.Routing.IEndpointRouteBuilder";
    public const string ExtendObjectTypeAttribute = "HotChocolate.Types.ExtendObjectTypeAttribute";
    public const string ServiceContractAttribute = "System.ServiceModel.ServiceContractAttribute";
    public const string AuthorizeData = "Microsoft.AspNetCore.Authorization.IAuthorizeData";
    public const string AllowAnonymous = "Microsoft.AspNetCore.Authorization.IAllowAnonymous";
    public const string MvcAuthorizationFilter = "Microsoft.AspNetCore.Mvc.Filters.IAuthorizationFilter";
    public const string MvcAsyncAuthorizationFilter = "Microsoft.AspNetCore.Mvc.Filters.IAsyncAuthorizationFilter";
    public const string AuthorizationRequirementData = "Microsoft.AspNetCore.Authorization.IAuthorizationRequirementData";
    public const string HostMetadata = "Microsoft.AspNetCore.Routing.IHostMetadata";
    public const string RequiredScopeMetadata = "Microsoft.Identity.Web.IAuthRequiredScopeMetadata";
    public const string RequiredScopeOrAppPermissionMetadata = "Microsoft.Identity.Web.IAuthRequiredScopeOrAppPermissionMetadata";
    public const string GraphQLAuthorizeAttribute = "HotChocolate.Authorization.AuthorizeAttribute";
    public const string GrpcCallContext = "ProtoBuf.Grpc.CallContext";
    public const string BindServiceMethodAttribute = "Grpc.Core.BindServiceMethodAttribute";
    public const string ServerCallContext = "Grpc.Core.ServerCallContext";
    public const string GrpcEndpointRouteBuilderExtensions = "Microsoft.AspNetCore.Builder.GrpcEndpointRouteBuilderExtensions";
    public const string MapAttribute = "ZeroAlloc.Mapping.MapAttribute`2";
    public const string ReverseMapAttribute = "ZeroAlloc.Mapping.ReverseMapAttribute`2";
    public const string ProtobufMessage = "Google.Protobuf.IMessage";

    // Without the @ of a namespace that is a keyword (My.@event), which is not part of its name in metadata.
    private static readonly SymbolDisplayFormat NamespaceMetadataName = new(typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces);

    /// <summary>The name <c>GetTypeByMetadataName</c> finds a type by.</summary>
    public static string MetadataName(this ITypeSymbol symbol)
    {
        var type = symbol is INamedTypeSymbol named ? named.OriginalDefinition : symbol;
        return type.ContainingType is { } containing
            ? containing.MetadataName() + "+" + type.MetadataName
            : type.ContainingNamespace is { IsGlobalNamespace: false } ns
                ? ns.ToDisplayString(NamespaceMetadataName) + "." + type.MetadataName
                : type.MetadataName;
    }

    public static bool Is(this ITypeSymbol? symbol, string metadataName) => symbol is { } && symbol.MetadataName() == metadataName;

    public static bool InheritsFrom(this ITypeSymbol symbol, string metadataName)
    {
        for (var current = symbol.BaseType; current is { }; current = current.BaseType)
        {
            if (current.Is(metadataName)) return true;
        }

        return false;
    }

    /// <summary>Whether a generator wrote a file, by its name or its header.</summary>
    public static bool IsGenerated(this SyntaxTree tree, CancellationToken cancellationToken) =>
        tree.FilePath.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase)
     || tree.GetRoot(cancellationToken).GetLeadingTrivia().Any(t => t.ToString().Contains("<auto-generated"));

    public static string FullyQualified(this ITypeSymbol symbol) => symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    public static string FullyQualifiedNullable(this ITypeSymbol symbol) =>
        symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat.AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier));
}

/// <summary>
///     Infers an operation host's transport from what the host declares (base type, transport attribute) and, failing that, from its name.
///     The rules are listed in the design document and in the LPAD1017 message.
/// </summary>
internal static class HostInference
{
    // A non-static *Endpoints class is still a Minimal API host;
    // LPAD1010 (with a code fix) asks for `static partial`.
    private static readonly (string Suffix, HostKind Kind, string Requires, string Library)[] NameRules =
    [
        ("Controller", HostKind.Controller, KnownNames.ControllerBase, "ASP.NET Core MVC"),
        ("Endpoints", HostKind.MinimalApi, KnownNames.EndpointRouteBuilder, "ASP.NET Core"),
        ("Api", HostKind.MinimalApi, KnownNames.EndpointRouteBuilder, "ASP.NET Core"),
        ("Service", HostKind.GrpcService, KnownNames.GrpcCallContext, "protobuf-net.Grpc"),
        ("Queries", HostKind.GraphQLQuery, KnownNames.ExtendObjectTypeAttribute, "HotChocolate"),
        ("Mutations", HostKind.GraphQLMutation, KnownNames.ExtendObjectTypeAttribute, "HotChocolate"),
    ];

    public static (HostKind Kind, string? Problem) Infer(INamedTypeSymbol host, Compilation compilation)
    {
        // A service base Grpc.Tools generated from a .proto carries [BindServiceMethod]: the host is proto-first, whatever its name.
        if (ProtoServiceBase(host) is { }) return Require(HostKind.GrpcProtoService, compilation, KnownNames.GrpcEndpointRouteBuilderExtensions, "Grpc.AspNetCore");

        if (host.InheritsFrom(KnownNames.ControllerBase)) return Require(HostKind.Controller, compilation, KnownNames.ControllerBase, "ASP.NET Core MVC");

        var extend = host.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is(KnownNames.ExtendObjectTypeAttribute));
        if (extend is { })
        {
            var operation = extend.ConstructorArguments.FirstOrDefault().Value as string
             ?? extend.NamedArguments.FirstOrDefault(n => n.Key == "Name").Value.Value as string;
            return operation switch
            {
                "Query" => (HostKind.GraphQLQuery, null),
                "Mutation" => (HostKind.GraphQLMutation, null),
                _ => (HostKind.Unknown, $"[ExtendObjectType] names '{operation}', not Query or Mutation"),
            };
        }

        foreach (var (suffix, kind, requires, library) in NameRules)
        {
            if (host.Name.EndsWith(suffix, StringComparison.Ordinal)) return Require(kind, compilation, requires, library);
        }

        return (HostKind.Unknown, "neither its base type, its attributes nor its name match a transport");
    }

    public static string Describe(this HostKind kind) => kind switch
    {
        HostKind.MinimalApi => "Minimal API",
        HostKind.Controller => "MVC controller",
        HostKind.GrpcService => "gRPC service",
        HostKind.GrpcProtoService => "proto-first gRPC service",
        HostKind.GraphQLQuery => "GraphQL query",
        HostKind.GraphQLMutation => "GraphQL mutation",
        HostKind.Unknown => "unknown",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>Whether the transport is HTTP with routes and verbs (Minimal API, MVC).</summary>
    public static bool IsHttp(this HostKind kind) => kind is HostKind.MinimalApi or HostKind.Controller;

    /// <summary>The Grpc.Tools service base the host derives (<c>Rockets.RocketsBase</c>), or null for any other host.</summary>
    public static INamedTypeSymbol? ProtoServiceBase(INamedTypeSymbol host)
    {
        for (var current = host.BaseType; current is { SpecialType: not SpecialType.System_Object }; current = current.BaseType)
        {
            foreach (var attribute in current.GetAttributes())
            {
                if (attribute.AttributeClass.Is(KnownNames.BindServiceMethodAttribute)) return current;
            }
        }

        return null;
    }

    private static (HostKind, string?) Require(HostKind kind, Compilation compilation, string metadataName, string library) =>
        compilation.GetTypeByMetadataName(metadataName) is { }
            ? (kind, null)
            : (HostKind.Unknown, $"it looks like a {kind.Describe()} host, but {library} is not referenced");
}
