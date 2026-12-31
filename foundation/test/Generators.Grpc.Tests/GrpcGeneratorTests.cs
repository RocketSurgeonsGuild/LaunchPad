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



}
