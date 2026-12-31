using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts;

/// <summary>
///     Which settings of a host a transport has no place for. <c>[OperationHost]</c> and <c>[Operation&lt;T&gt;]</c> are on a host of one transport,
///     so such a setting is a mistake there. The <c>[ApiOperation]</c> of a request is for every host that lists it, and is left out where it says
///     nothing. A setting that says who may call is not here: a transport enforces it or reports it.
/// </summary>
internal static class SettingEffects
{
    /// <summary>Why a setting has no effect on a host, as the end of a sentence, or null where it has one.</summary>
    /// <param name="kind">The transport of the host.</param>
    /// <param name="setting">The name of a setting of <c>[OperationHost]</c> or <c>[Operation&lt;T&gt;]</c>. What both have means the same.</param>
    public static string? WhyNone(HostKind kind, string setting) => kind switch
    {
        HostKind.GrpcService or HostKind.GrpcProtoService => setting switch
        {
            "RoutePrefix" or "Route" or "Verb" => "gRPC has no routes and verbs",
            "Version" or "VersionInQueryString" => "a gRPC service is versioned by its package",
            "Audience" or "Tags" => "no OpenAPI document describes it",
            "Summary" or "Description" => "a gRPC service has no descriptions",
            "Name" when kind == HostKind.GrpcService => "a code-first service names its methods after the requests, so rename the request",
            "Group" when kind == HostKind.GrpcProtoService => "its .proto names the service",
            _ => null,
        },
        // The verb says whether an operation is a query or a mutation.
        HostKind.GraphQLMutation => setting switch
        {
            "RoutePrefix" or "Route" => "a GraphQL field has no route",
            "Version" or "VersionInQueryString" => "a GraphQL schema has no API versions",
            "Audience" or "Tags" => "no OpenAPI document describes it",
            "Group" => "a GraphQL field is in no group",
            _ => null,
        },
        HostKind.Unknown => throw new NotImplementedException(),
        HostKind.MinimalApi => throw new NotImplementedException(),
        HostKind.Controller => throw new NotImplementedException(),
        HostKind.GraphQLQuery => throw new NotImplementedException(),
        _ => null,
    };
}
