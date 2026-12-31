# AzureServiceBusEventSender Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.producers.azureservicebus.md)
- Type: [AzureServiceBusEventSender](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.producers.azureservicebus/azureservicebuseventsender.md)
- Kind: `Properties`
- Members: `1`

Sends one event of an event host to its topic. The code LaunchPad's analyzer writes for the host makes one for each event.

<a id="maxsendduration"></a>

## MaxSendDuration

- Name: `MaxSendDuration`
- Modifiers: `get`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3822-merge.Sha.e1b0382b3c2a949a595a9651377586c9d44e6118/eventing/src/Events.Producers.AzureServiceBus/AzureServiceBusEventSender.cs#L36)

The longest one call of `IEventSender.SendAsync` can take, whatever the broker does. An outbox only sends while it is sure to be the one that sends for at least this long.

```csharp
public TimeSpan MaxSendDuration { get; }
```
