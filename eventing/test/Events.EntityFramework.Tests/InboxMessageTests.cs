using Rocket.Surgery.LaunchPad.Events;

namespace Events.EntityFramework.Tests;

/// <summary>The row of a handled event.</summary>
public class InboxMessageTests
{
    // The key is in the applications' databases. Made in any other way it would be found for none of the events in them, and each that is delivered
    // again after an update would be handled again.
    [Test]
    [Arguments(null, "3825B77ABA08A4EC840C8198D53F5C77BBAA549018959EBAC55C5F242A75A347")]
    [Arguments("/mission-control/ü", "02E8D7FEE61F582B8C7D81B22812BD8CE99FE960D5A7D83DA162FC55EB14B87E")]
    public async Task Should_Keep_The_Key_Of_An_Event(string? source, string key)
    {
        var message = InboxMessage.Create("crew", "Launched", source, "1", DateTimeOffset.UnixEpoch);

        await Convert.ToHexString(message.Key).Should().BeEqualTo(key);
    }
}
