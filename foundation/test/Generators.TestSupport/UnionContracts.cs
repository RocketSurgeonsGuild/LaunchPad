namespace Generators.TestSupport;

/// <summary>
///     Union contracts as Keryx requests, with native C# 15 <c>union</c> declarations. The other tests here declare hand-written
///     custom unions (a <c>[Union]</c> struct implementing <c>IUnion</c>), which the generators detect the same way.
/// </summary>
public static class UnionContracts
{
    /// <summary>A request of the union contracts: a <c>readonly record struct</c> implementing Keryx's request or stream request interface.</summary>
    public static string Request(string container, string parameters, string response, string? extra = null, bool stream = false) =>
        $$"""
            public static class {{container}}
            {
                [DataContract] public readonly record struct Request({{parameters}}) : {{( stream ? "IStreamRequest" : "IRequest" )}}<{{response}}>;
                {{extra}}
            }
            """;

    /// <summary>
    /// 
    /// </summary>
    /// <summary>The contracts: a request for each way a union response can answer.</summary>
    /// <param name="mediator">The mediator of the requests.</param>
    /// <param name="referencesFoundation">Whether the project references Foundation, and has its <c>NoContent</c> from there.</param>
    public static string For(Mediator mediator, bool referencesFoundation = false)
    {
        static string Union(string name, params string[] cases) => $"public union {name}({string.Join(", ", cases)});";

        return $$"""
            #nullable enable
            using Keryx;
            using System.Runtime.Serialization;
            using Rocket.Surgery.LaunchPad.Api;

            {{( referencesFoundation ? "" : """
            // Foundation's value case that answers with nothing, which the generators know by name.
            namespace Rocket.Surgery.LaunchPad.Foundation
            {
                public readonly record struct NoContent;
            }
            """ )}}

            namespace Sample.Contracts.Rockets
            {
                [DataContract] public sealed record RocketModel([property: DataMember(Order = 1)] System.Guid Id, [property: DataMember(Order = 2)] string Name);

                [DataContract] public sealed record RocketNotFound([property: DataMember(Order = 1)] System.Guid Id);
                public sealed record Forbidden;
                [DataContract] public sealed record ValidationFailed([property: DataMember(Order = 1)] string[] Errors);
                [DataContract] public sealed record NameConflict([property: DataMember(Order = 1)] string Name);
                [ApiError(422, GrpcStatus = 9, GraphQLCode = "UNPROCESSABLE")]
                [DataContract] public sealed record NotReady([property: DataMember(Order = 1)] string Reason);

                {{Union("GetRocketResult", "RocketModel", "RocketNotFound", "Forbidden")}}
                {{Union("CreateRocketResult", "CreateRocket.Response", "ValidationFailed", "NameConflict")}}
                {{Union("DeleteRocketResult", "Rocket.Surgery.LaunchPad.Foundation.NoContent", "RocketNotFound")}}
                {{Union("LaunchRocketResult", "RocketModel", "NotReady", "RocketNotFound")}}

                {{Request("GetRocket", "[property: DataMember(Order = 1)] System.Guid Id", "GetRocketResult")}}
                {{Request("CreateRocket", "[property: DataMember(Order = 1)] string Name", "CreateRocketResult", "[Creates(typeof(GetRocket.Request))] [DataContract] public sealed record Response([property: DataMember(Order = 1)] System.Guid Id);")}}
                {{Request("DeleteRocket", "[property: DataMember(Order = 1)] System.Guid Id", "DeleteRocketResult")}}
                {{Request("LaunchRocket", "[property: DataMember(Order = 1)] System.Guid Id", "LaunchRocketResult")}}
                {{Request("ListLaunches", "[property: DataMember(Order = 1)] string? Name", "LaunchRocketResult", stream: true)}}
            }
            """;
    }

    /// <summary>A host listing the union operations; GraphQL mutation hosts leave out the query.</summary>
    public static string Host(HostCase host)
    {
        var declaration = host switch
        {
            HostCase.MinimalApi => "public static partial class RocketsEndpoints;",
            HostCase.Controller => "public partial class RocketsController;",
            HostCase.GrpcService => "public partial class RocketsService;",
            HostCase.GraphQLMutation => "public partial class RocketsMutations;",
            _ => throw new ArgumentOutOfRangeException(nameof(host)),
        };
        return $$"""
            #nullable enable
            using Rocket.Surgery.LaunchPad.Api;
            using Sample.Contracts.Rockets;

            namespace Sample.Server
            {
                {{( host == HostCase.GraphQLMutation ? "" : "[Operation<GetRocket.Request>]\n    [Operation<ListLaunches.Request>]" )}}
                [Operation<CreateRocket.Request>]
                [Operation<DeleteRocket.Request>]
                [Operation<LaunchRocket.Request>]
                {{declaration}}
            }
            """;
    }
}
