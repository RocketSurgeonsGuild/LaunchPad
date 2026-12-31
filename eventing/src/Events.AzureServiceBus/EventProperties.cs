namespace Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

/// <summary>
///     The names of the application properties a message has the attributes of CloudEvents in.
/// </summary>
internal static class EventProperties
{
    public const string Prefix = "cloudEvents_";

    // The other prefix the AMQP binding allows, which a receiver has to know too.
    public const string OtherPrefix = "cloudEvents:";
}
