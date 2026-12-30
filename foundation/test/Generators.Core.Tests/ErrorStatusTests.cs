using System.Text.RegularExpressions;

namespace Generators.Core.Tests;

/// <summary>
///     The gRPC status and the GraphQL code of an error case whose <c>[ApiError]</c> names only an HTTP status, and whose name says nothing: each
///     row of the generators' two tables, the first and last status of each range, and what none of them names.
/// </summary>
public class ErrorStatusTests() : GeneratorTest()
{
    private static readonly (int Http, string Grpc, string GraphQL)[] _statuses =
    [
        (300, "Internal", "INTERNAL_SERVER_ERROR"),
        (399, "Internal", "INTERNAL_SERVER_ERROR"),
        (400, "InvalidArgument", "BAD_USER_INPUT"),
        (401, "Unauthenticated", "UNAUTHENTICATED"),
        (402, "FailedPrecondition", "BAD_REQUEST"),
        (403, "PermissionDenied", "FORBIDDEN"),
        (404, "NotFound", "NOT_FOUND"),
        (405, "FailedPrecondition", "BAD_REQUEST"),
        (409, "FailedPrecondition", "CONFLICT"),
        (410, "NotFound", "NOT_FOUND"),
        (412, "Aborted", "PRECONDITION_FAILED"),
        (422, "InvalidArgument", "BAD_USER_INPUT"),
        (429, "ResourceExhausted", "BAD_REQUEST"),
        (498, "FailedPrecondition", "BAD_REQUEST"),
        (499, "Cancelled", "BAD_REQUEST"),
        (500, "Internal", "INTERNAL_SERVER_ERROR"),
        (501, "Unimplemented", "INTERNAL_SERVER_ERROR"),
        (502, "Internal", "INTERNAL_SERVER_ERROR"),
        (503, "Unavailable", "INTERNAL_SERVER_ERROR"),
        (504, "DeadlineExceeded", "INTERNAL_SERVER_ERROR"),
        (505, "Internal", "INTERNAL_SERVER_ERROR"),
        (599, "Internal", "INTERNAL_SERVER_ERROR"),
    ];

    [Test]
    public async Task Should_Answer_The_Grpc_Status_Of_An_Http_Status()
    {
        var written = await Generate(HostCase.GrpcService, "public partial class RocketsService;");

        await Statuses(written, http => $"(?<=ApiGrpcErrors\\.Error\\(StatusCode\\.)\\w+(?=, \"Case{http}\")").Should().BeEquivalentTo(_statuses.Select(it => $"{it.Http} {it.Grpc}"), CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Answer_The_GraphQL_Code_Of_An_Http_Status()
    {
        var written = await Generate(HostCase.GraphQLMutation, "public partial class RocketMutations;");

        await Statuses(written, http => $"(?<=ApiGraphQLErrors\\.Error\\(\"Case{http}\", \")\\w+").Should().BeEquivalentTo(_statuses.Select(it => $"{it.Http} {it.GraphQL}"), CollectionOrdering.Matching);
    }

    private static IEnumerable<string> Statuses(string written, Func<int, string> pattern) => _statuses.Select(it => $"{it.Http} {Regex.Match(written, pattern(it.Http)).Value}");

    private async Task<string> Generate(HostCase host, string declaration)
    {
        var contracts = await CompileContracts(Mediator.Keryx, "namespace Sample.Contracts { public sealed record Placeholder; }");
        var server = host is HostCase.GrpcService ? GrpcServer(Mediator.Keryx, contracts) : GraphQLServer(Mediator.Keryx, contracts);
        var result = await server
                          .AddSources(
                               $$"""
                               #nullable enable
                               using Keryx;
                               using Rocket.Surgery.LaunchPad.Api;
                               using System.Runtime.Serialization;

                               namespace Sample.Server
                               {
                                   [DataContract] public sealed record RocketModel([property: DataMember(Order = 1)] System.Guid Id);
                                   {{string.Join("\n    ", _statuses.Select(it => $"[ApiError({it.Http})] [DataContract] public sealed record Case{it.Http}([property: DataMember(Order = 1)] System.Guid Id);"))}}

                                   public union LaunchRocketResult(RocketModel, {{string.Join(", ", _statuses.Select(it => $"Case{it.Http}"))}});
                                   public static class LaunchRocket { [DataContract] public sealed record Request([property: DataMember(Order = 1)] System.Guid Id) : IRequest<LaunchRocketResult>; }

                                   [Operation<LaunchRocket.Request>]
                                   {{declaration}}
                               }
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);
        return string.Join("\n", result.Results.Values.SelectMany(it => it.SyntaxTrees).Select(it => it.ToString()));
    }
}
