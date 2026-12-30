using Microsoft.CodeAnalysis;

namespace Generators.Core.Tests;

/// <summary>
///     A setting written twice, as happens in the middle of an edit, is the compiler's error (CS0643). The generators take the first value and
///     still write every operation of the project, so the editor shows that one error and not one for each use of a generated member.
/// </summary>
public class RepeatedSettingTests() : GeneratorTest()
{
    private const string Requests = """
        #nullable enable
        using Keryx;
        using Rocket.Surgery.LaunchPad.Api;
        using System.Runtime.Serialization;

        namespace Sample.Server
        {
            [DataContract] public sealed record RocketModel([property: DataMember(Order = 1)] System.Guid Id);

            [ApiError(409, GrpcStatus = 10, GrpcStatus = 15, GraphQLCode = "FIRST_CODE", GraphQLCode = "SECOND_CODE")]
            [DataContract] public sealed record RocketBusy([property: DataMember(Order = 1)] System.Guid Id);

            public union LaunchRocketResult(RocketModel, RocketBusy);
            public static class LaunchRocket { [DataContract] public sealed record Request([property: DataMember(Order = 1)] System.Guid Id) : IRequest<LaunchRocketResult>; }
            public static class RenameRocket { [DataContract] public sealed record Request([property: DataMember(Order = 1)] System.Guid Id) : IRequest<RocketModel>; }
        }
        """;

    [Test]
    [Arguments(HostCase.MinimalApi, "public static partial class RocketsEndpoints;", "FirstName", "first-group")]
    [Arguments(HostCase.Controller, "public partial class RocketsController;", "FirstName", "first-group")]
    [Arguments(HostCase.GrpcService, "public partial class RocketsService;", "StatusCode.Aborted")]
    [Arguments(HostCase.GraphQLMutation, "public partial class RocketMutations;", "firstName", "FIRST_CODE")]
    public async Task Should_Write_Every_Operation_With_The_First_Value(HostCase host, string declaration, params string[] used)
    {
        var contracts = await CompileContracts(Mediator.Keryx, "namespace Sample.Contracts { public sealed record Placeholder; }");
        var server = host switch
        {
            HostCase.MinimalApi => Server(Mediator.Keryx, contracts),
            HostCase.Controller => Controllers(Mediator.Keryx, contracts),
            HostCase.GrpcService => GrpcServer(Mediator.Keryx, contracts),
            HostCase.GraphQLMutation => GraphQLServer(Mediator.Keryx, contracts),
            _ => throw new ArgumentOutOfRangeException(nameof(host)),
        };
        var result = await server
                          .ExpectCompilerDiagnostics("CS0643")
                          .AddSources(
                               Requests,
                               $$"""
                               using Rocket.Surgery.LaunchPad.Api;

                               namespace Sample.Server
                               {
                                   [OperationHost(Group = "first-group", Group = "second-group")]
                                   [Operation<LaunchRocket.Request>(Name = "FirstName", Name = "SecondName")]
                                   [Operation<RenameRocket.Request>]
                                   {{declaration}}
                               }
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        // The compiler's own error for each of the four, and nothing else.
        await result.FinalDiagnostics.Where(z => z.Severity == DiagnosticSeverity.Error).Select(z => z.Id).Should().BeEquivalentTo(["CS0643", "CS0643", "CS0643", "CS0643"]);

        var written = string.Join("\n", result.Results.Values.SelectMany(z => z.SyntaxTrees).Select(z => z.ToString()));
        await written.Should().Contain("RenameRocket.Request");
        // Not every server uses every setting: a gRPC service names its methods after the requests, for one.
        foreach (var first in used) await written.Should().Contain(first);
        foreach (var second in new[] { "SecondName", "secondName", "second-group", "SECOND_CODE", "DataLoss" }) await written.Should().NotContain(second);
    }

    [Test]
    public async Task Should_Write_Every_Operation_Of_A_Proto_First_Service_With_The_First_Value()
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx));
        var result = await ProtoGrpcServer(Mediator.Keryx, contracts)
                          .ExpectCompilerDiagnostics("CS0643")
                          .AddSources(
                               ProtoFirst.RocketsProto,
                               ProtoFirst.RocketsMappings,
                               ProtoFirst.Host("[Operation<GetRocket.Request>(Name = \"GetRocket\", Name = \"FindRocket\")]")
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await result.FinalDiagnostics.Where(z => z.Severity == DiagnosticSeverity.Error).Select(z => z.Id).Should().BeEquivalentTo(["CS0643"]);
        await result.Results.Values.SelectMany(z => z.Diagnostics).Should().BeEmpty();
    }
}
