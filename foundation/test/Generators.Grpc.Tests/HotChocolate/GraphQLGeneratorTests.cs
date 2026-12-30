namespace Generators.Grpc.Tests;

public class GraphQLGeneratorTests() : GeneratorTest()
{
    [Test]
    [Arguments(Mediator.Keryx)]
    public async Task Should_Generate_Mutations(Mediator mediator)
    {
        var contracts = await CompileContracts(mediator, Contracts.For(mediator));
        var result = await GraphQLServer(mediator, contracts).AddSources(Contracts.MutationHost).Build().GenerateAsync(TestContext.CancellationToken);

        await Verify(result).UseParameters(mediator);
    }


    // Queries aren't generated: they usually return IQueryable for paging and filtering (LPAD1017).
    [Test]
    public async Task Should_Report_A_Queries_Host()
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx));
        var result = await GraphQLServer(Mediator.Keryx, contracts)
                          .AddSources(
                               """
                               using Rocket.Surgery.LaunchPad.Api;
                               using Sample.Contracts.Rockets;

                               [Operation<GetRocket.Request>] public partial class RocketsQueries;
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }
}
