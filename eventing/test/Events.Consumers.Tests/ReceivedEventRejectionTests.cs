using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Events.Consumers.Tests;

public class ReceivedEventRejectionTests
{
    // Who reads the dead letters has only this text to see what was wrong.
    [Test]
    public async Task Should_Say_Which_Member_Was_Wrong_And_How()
    {
        var problem = new UnprocessableEntity
        {
            Errors = new Dictionary<string, ValidationError[]>
            {
                ["Name"] = [new("MinLength", "Name is too short."), new("Matches", "Name is not a name.")],
                ["Stages[2].Thrust"] = [new("GreaterThan", "Thrust must be greater than 0.")],
                [""] = [new("TooFewStages", "A rocket needs a stage.")],
            },
        };

        var rejected = await Assert.That(new ReceivedEventRejection().Create(problem).Value).IsTypeOf<Reject>();

        await rejected!.Reason.Should().BeEqualTo(RejectReasons.Invalid);
        await rejected.Description.Should().BeEqualTo("Name: Name is too short. Name is not a name.; Stages[2].Thrust: Thrust must be greater than 0.; A rocket needs a stage.");
    }
}
