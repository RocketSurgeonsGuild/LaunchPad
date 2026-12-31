# EventSubscription Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.events.consumers.azureservicebus.md)
- Type: [EventSubscription](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventsubscription.md)
- Kind: `Constructors`
- Members: `1`

A subscription an event host receives an event from. LaunchPad's Azure Functions package makes a function for each.

<a id="constructor"></a>
<a id="constructor-string-string-string-func-iserviceprovider-ieventreceiver"></a>

## EventSubscription(string, string, string, Func<IServiceProvider, IEventReceiver>)

- Name: `Constructor(string, string, string, Func<IServiceProvider, IEventReceiver>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3739-merge.Sha.2d9914cb04bc5347d2b404316af5b036d6bf3b44/eventing/src/Events.Consumers.AzureServiceBus/EventSubscription.cs#L14-L34)

A subscription an event host receives an event from. LaunchPad's Azure Functions package makes a function for each.

```csharp
public sealed class EventSubscription
{
    public EventSubscription(
        string topic,
        string name,
        string eventHost,
        Func<IServiceProvider, IEventReceiver> receiver)
    {
        // ...
    }
}
```

## Parameters

- `topic` (`string`)
  The topic's name, which is the event's.
- `name` (`string`)
  The subscription's name.
- `eventHost` (`string`)
  The full name of the event host.
- `receiver` (`Func<IServiceProvider, IEventReceiver>`)
  Makes what handles the event. It is called once, when the application starts.
