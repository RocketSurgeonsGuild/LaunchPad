using Keryx;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Core.Models;
using Sample.Core.Operations.Rockets;
using Serilog.Events;

namespace Sample.Core.Tests.Rockets;

public class UpdateRocketTests() : HandleTestHostBase(LogEventLevel.Verbose)
{
    [Test]
    public async Task Should_Not_Patch_A_Missing_Rocket()
    {
        await using var scope = ServiceProvider.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(new EditRocket.PatchRequest { Id = RocketId.Create(), }.ResetChanges(), TestContext.CancellationToken);

        await result.Value.Should().BeOfType(typeof(NotFound));
    }
}
