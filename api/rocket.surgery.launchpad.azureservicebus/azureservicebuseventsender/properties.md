# AzureServiceBusEventSender Properties

- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus.md)
- Type: [AzureServiceBusEventSender](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/azureservicebuseventsender.md)
- Kind: `Properties`
- Members: `1`

Sends one event of an event host to its topic. The code LaunchPad's analyzer writes for the host makes one for each event.

<a id="maxsendduration"></a>

## MaxSendDuration

- Name: `MaxSendDuration`
- Modifiers: `get`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.62fdc872addd93b9ee2094853a8e4fbef2bb8956/eventing/src/AzureServiceBus/AzureServiceBusEventSender.cs#L38)

The longest one call of `IEventSender.SendAsync` can take, whatever the broker does. An outbox only sends while it is sure to be the one that sends for at least this long.

```csharp
public TimeSpan MaxSendDuration { get; }
```
