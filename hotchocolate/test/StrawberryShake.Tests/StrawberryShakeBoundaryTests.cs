using Rocket.Surgery.LaunchPad.StrawberryShake;

namespace StrawberryShake.Tests;

public class StrawberryShakeBoundaryTests
{
    [Test]
    public async Task StrawberryShake_Does_Not_Reference_NodaTime()
    {
        var references = typeof(JsonElementScalarSerializer<>).Assembly.GetReferencedAssemblies().Select(x => x.Name).ToList();

        await references.Should().NotContain("NodaTime");
        await references.Should().NotContain("Rocket.Surgery.LaunchPad.NodaTime");
    }
}
