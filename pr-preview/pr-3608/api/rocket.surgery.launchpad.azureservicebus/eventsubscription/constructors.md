# EventSubscription Constructors

- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus](/LaunchPad/pr-preview/pr-3608/api/rocket.surgery.launchpad.azureservicebus.md)
- Type: [EventSubscription](/LaunchPad/pr-preview/pr-3608/api/rocket.surgery.launchpad.azureservicebus/eventsubscription.md)
- Kind: `Constructors`
- Members: `1`

A subscription an event host receives an event from. LaunchPad's Azure Functions package makes a function for each.

<a id="constructor"></a>
<a id="constructor-string-string-func-iserviceprovider-ieventreceiver"></a>

## EventSubscription(string, string, Func<IServiceProvider, IEventReceiver>)

- Name: `Constructor(string, string, Func<IServiceProvider, IEventReceiver>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3608-merge.Sha.94f1814e814a1d24dbab4419d90802ef78db43f3/src/AzureServiceBus/EventSubscription.cs#L15-L30)

A subscription an event host receives an event from. LaunchPad's Azure Functions package makes a function for each.

```csharp
public sealed class EventSubscription
{
    public EventSubscription(
        string topic,
        string name,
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
- `receiver` (`Func<IServiceProvider, IEventReceiver>`)
  Makes what handles the event. It is called once, when the application starts.
