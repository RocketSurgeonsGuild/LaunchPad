namespace Generators.TestSupport;

/// <summary>
///     The contracts of the diagnostic matrix as Keryx requests: the rockets operations plus one request per binding problem. With
///     <c>dataContracts</c>, every carried type has <c>[DataContract]</c>/<c>[DataMember]</c>, so gRPC hosts report nothing about serialization.
/// </summary>
public static class MatrixContracts
{
    private enum Shape
    {
        Unary,
        Stream,
        Void,
        None,
    }

    public static string For(Mediator mediator, bool dataContracts)
    {
        string DataContract() => dataContracts ? "[global::System.Runtime.Serialization.DataContract] " : "";

        string Parameters(string parameters) =>
            dataContracts
                ? string.Join(", ", parameters.Split(", ").Select((p, i) => $"[property: global::System.Runtime.Serialization.DataMember(Order = {i + 1})] {p}"))
                : parameters;

        string Request(string container, string parameters, Shape shape, string response, string? extra = null)
        {
            var marker = shape switch
            {
                Shape.Unary => $" : IRequest<{response}>",
                Shape.Stream => $" : IStreamRequest<{response}>",
                Shape.Void => " : IRequest",
                Shape.None => "",
                _ => throw new ArgumentOutOfRangeException(nameof(shape)),
            };
            return $$"""
                public static class {{container}}
                {
                    {{DataContract()}}public readonly record struct Request({{Parameters(parameters)}}){{marker}};
                    {{extra}}
                }
                """;
        }

        return $$"""
            #nullable enable
            using Keryx;
            using Rocket.Surgery.LaunchPad.Api;


            namespace Sample.Contracts.Rockets
            {
                {{DataContract()}}public sealed record RocketModel({{Parameters("System.Guid Id, string Name")}});

                public readonly struct Unparsable { }

                {{DataContract()}}public sealed record Exploded({{Parameters("string Reason")}});

                [System.Runtime.CompilerServices.Union]
                public readonly struct LaunchResult : System.Runtime.CompilerServices.IUnion
                {
                    public LaunchResult(RocketModel value) => Value = value;
                    public LaunchResult(Exploded value) => Value = value;
                    public object? Value { get; }
                }

                {{Request("GetRocket", "System.Guid Id", Shape.Unary, "RocketModel?")}}
                {{Request("ListRockets", "string? Name", Shape.Stream, "RocketModel")}}
                {{Request("CreateRocket", "string Name", Shape.Unary, "Response", $"[Creates(typeof(GetRocket.Request))] {DataContract()}public sealed record Response({Parameters("System.Guid Id")});")}}
                {{Request("EditRocket", "System.Guid Id, string Name", Shape.Unary, "RocketModel")}}
                {{Request("DeleteRocket", "System.Guid Id", Shape.Void, "")}}
                {{Request("FindRocket", "System.Guid Id", Shape.Unary, "RocketModel")}}
                {{Request("LocateRocket", "[property: ApiRoute] System.Guid Id", Shape.Unary, "RocketModel")}}
                {{Request("SearchRockets", "RocketModel Filter", Shape.Unary, "RocketModel")}}
                {{Request("GetRocketByCode", "Unparsable Code", Shape.Unary, "RocketModel")}}
                {{Request("OrphanRocket", "System.Guid Id", Shape.None, "")}}
                {{Request("LaunchRocket", "System.Guid Id", Shape.Unary, "LaunchResult")}}

                public static class GetRocketSnapshot
                {
                    public readonly struct Request : IRequest<RocketModel> { public System.Guid Id { get; } }
                }
            }
            """;
    }
}
