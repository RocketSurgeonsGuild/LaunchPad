namespace Api.Generators.Tests;

/// <summary>
///     The rockets contracts as Keryx requests, laid out the way LaunchPad's samples are: nested <c>X.Request</c> types.
/// </summary>
internal static class Contracts
{
    public static string For(Mediator mediator) =>
        Shared("using Keryx;", "IRequest<RocketModel?>", "IStreamRequest<RocketModel>", "IRequest<Response>", "IRequest<RocketModel>", "IRequest", "readonly record struct");

    private static string Shared(string usings, string get, string list, string create, string edit, string delete, string kind) => $$"""
        #nullable enable
        {{usings}}
        using Rocket.Surgery.LaunchPad.Api;

        namespace Sample.Contracts.Rockets
        {
            public sealed record RocketModel(System.Guid Id, string Name);

            public static class GetRocket
            {
                [ApiOperation(Summary = "Load a rocket")]
                public {{kind}} Request(System.Guid Id) : {{get}};
            }

            public static class ListRockets { public {{kind}} Request(string? Name) : {{list}}; }

            public static class CreateRocket
            {
                public {{kind}} Request(string Name) : {{create}};
                [Creates(typeof(GetRocket.Request))] public sealed record Response(System.Guid Id);
            }

            public static class EditRocket { public {{kind}} Request(System.Guid Id, string Name) : {{edit}}; }

            public static class DeleteRocket { public {{kind}} Request(System.Guid Id) : {{delete}}; }
        }
        """;

    public const string ServerHost = """
        #nullable enable
        using Rocket.Surgery.LaunchPad.Api;
        using Sample.Contracts.Rockets;

        namespace Sample.Server
        {
            [Operation<GetRocket.Request>]
            [Operation<ListRockets.Request>]
            [Operation<CreateRocket.Request>]
            [Operation<EditRocket.Request>]
            [Operation<DeleteRocket.Request>]
            public static partial class RocketsEndpoints;
        }
        """;


    public const string ControllerHost = """
        #nullable enable
        using Rocket.Surgery.LaunchPad.Api;
        using Sample.Contracts.Rockets;

        namespace Sample.Server
        {
            [Operation<GetRocket.Request>]
            [Operation<ListRockets.Request>]
            [Operation<CreateRocket.Request>]
            [Operation<EditRocket.Request>]
            [Operation<DeleteRocket.Request>]
            public partial class RocketsController;
        }
        """;

    public const string GrpcServiceHost = """
        #nullable enable
        using Rocket.Surgery.LaunchPad.Api;
        using Sample.Contracts.Rockets;

        namespace Sample.Server
        {
            [Operation<GetRocket.Request>]
            [Operation<ListRockets.Request>]
            [Operation<CreateRocket.Request>]
            [Operation<EditRocket.Request>]
            [Operation<DeleteRocket.Request>]
            public partial class RocketsService;
        }
        """;


    public const string MutationHost = """
        #nullable enable
        using Rocket.Surgery.LaunchPad.Api;
        using Sample.Contracts.Rockets;

        namespace Sample.Server
        {
            [Operation<CreateRocket.Request>]
            [Operation<EditRocket.Request>]
            [Operation<DeleteRocket.Request>]
            public partial class RocketsMutations;
        }
        """;

}
