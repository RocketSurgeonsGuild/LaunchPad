# AzureServiceBusEventSender Properties

- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus](/LaunchPad/pr-preview/pr-3599/api/rocket.surgery.launchpad.azureservicebus.md)
- Type: [AzureServiceBusEventSender](/LaunchPad/pr-preview/pr-3599/api/rocket.surgery.launchpad.azureservicebus/azureservicebuseventsender.md)
- Kind: `Properties`
- Members: `1`

Sends one event of an event host to its topic. The code LaunchPad's analyzer writes for the host makes one for each event.

<a id="maxsendduration"></a>

## MaxSendDuration

- Name: `MaxSendDuration`
- Modifiers: `get`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3599-merge.Sha.d8f993159206a21e5d13c3e09cb36bda1ee0455b/src/AzureServiceBus/AzureServiceBusEventSender.cs#L38)

The longest one call of `IEventSender.SendAsync` can take, whatever the broker does. An outbox only sends while it is sure to be the one that sends for at least this long.

```csharp
public TimeSpan MaxSendDuration { get; }
```
