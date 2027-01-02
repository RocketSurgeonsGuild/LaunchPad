namespace Generators.Grpc.Tests;

public class GrpcGeneratorTests() : GeneratorTest()
{
    [Test]
    public async Task Should_Generate_A_Service()
    {
        var contracts = await CompileContracts(Contracts.Source);
        var result = await GrpcServer(contracts).AddSources(Contracts.GrpcServiceHost).Build().GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    // protobuf-net gives a message the compatibility level of its own type, never that of the message it is in: without its own line in
    // the model the ID of a crew member, which only a list in a response has, would be protobuf-net's bcl.proto Guid in the .proto.
    [Test]
    public async Task Should_Configure_The_Messages_Inside_A_Message()
    {
        var contracts = await CompileContracts(Contracts.Source);
        var result = await GrpcServer(contracts)
                          .AddSources(
                               """
                               #nullable enable
                               using System;
                               using System.Collections.Generic;
                               using System.Runtime.Serialization;
                               using Keryx;
                               using Rocket.Surgery.LaunchPad.Api;

                               namespace Sample.Server
                               {
                                   [DataContract] public sealed record Badge([property: DataMember(Order = 1)] Guid Number);
                                   [DataContract] public sealed record Member([property: DataMember(Order = 1)] Guid Id, [property: DataMember(Order = 2)] Badge? Badge);
                                   [DataContract] public sealed record Crew([property: DataMember(Order = 1)] IReadOnlyList<Member> Members, [property: DataMember(Order = 2)] Dictionary<string, Member[]> Shifts);
                                   // Not a contract: protobuf-net can't carry it, and it is none of this model's.
                                   public sealed record Plain(Guid Id);
                                   public static class GetCrew
                                   {
                                       [DataContract] public sealed record Request([property: DataMember(Order = 1)] Guid RocketId, Plain? Ignored = null) : IRequest<Crew>;
                                   }

                                   [Operation<GetCrew.Request>]
                                   public partial class CrewService;
                               }
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await result.Results.Values.SelectMany(r => r.Diagnostics).Select(d => d.ToString()).Should().BeEmpty();
        var configured = result
                        .Results.Values.SelectMany(r => r.SyntaxTrees)
                        .SelectMany(tree => System.Text.RegularExpressions.Regex.Matches(tree.ToString(), @"__ConfigureGrpcType\(typeof\(global::Sample\.Server\.([\w.]+)\), (\S+)\);"))
                        .Select(match => $"{match.Groups[1].Value} {match.Groups[2].Value}");

        // The deepest first, with the names protobuf-net gives them, then what the operation carries.
        await configured.Should().BeEquivalentTo(["Badge null", "Member null", "GetCrew.Request \"GetCrewRequest\"", "Crew null"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }
}
