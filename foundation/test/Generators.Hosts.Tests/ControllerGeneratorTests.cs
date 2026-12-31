namespace Generators.Hosts.Tests;

public class ControllerGeneratorTests() : GeneratorTest()
{
    [Test]
    public async Task Should_Generate_Actions()
    {
        var contracts = await CompileContracts(Contracts.Source);
        var result = await Controllers(contracts).AddSources(Contracts.ControllerHost).Build().GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

    [Test]
    public async Task Should_Keep_What_The_Host_Declares()
    {
        var contracts = await CompileContracts(Contracts.Source);
        var result = await Controllers(contracts)
                          .AddSources(
                               """
                               using Microsoft.AspNetCore.Mvc;
                               using Rocket.Surgery.LaunchPad.Api;
                               using Sample.Contracts.Rockets;

                               [ApiController]
                               [Route("v1/[controller]")]
                               [Operation<GetRocket.Request>(Policy = new[] { "rockets.read" }, Tags = new[] { "search" })]
                               [Operation<CreateRocket.Request>(Roles = new[] { "pilot" }, AuthenticationSchemes = new[] { "Bearer" })]
                               [Operation<DeleteRocket.Request>(AllowAnonymous = true, Summary = "Remove a rocket", Description = "Gone for good.")]
                               public partial class FleetController : ControllerBase
                               {
                                   public string Hello() => "hand-written actions stay";
                               }
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Verify(result);
    }

}
