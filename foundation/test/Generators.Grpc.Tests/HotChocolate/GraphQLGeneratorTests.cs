namespace Generators.Grpc.Tests;

public class GraphQLGeneratorTests() : GeneratorTest()
{
    [Test]
    public async Task Should_Generate_Mutations()
    {
        var contracts = await CompileContracts(Contracts.Source);
        var result = await GraphQLServer(contracts).AddSources(Contracts.MutationHost).Build().GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }


    // Queries aren't generated: they usually return IQueryable for paging and filtering (LPAD1017).
    [Test]
    public async Task Should_Report_A_Queries_Host()
    {
        var contracts = await CompileContracts(Contracts.Source);
        var result = await GraphQLServer(contracts)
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
