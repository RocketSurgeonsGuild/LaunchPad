# AzureServiceBusEventSender Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.events.producers.azureservicebus.md)
- Type: [AzureServiceBusEventSender](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.events.producers.azureservicebus/azureservicebuseventsender.md)
- Kind: `Methods`
- Members: `2`

Sends one event of an event host to its topic. The code LaunchPad's analyzer writes for the host makes one for each event.

<a id="create"></a>
<a id="create-iserviceprovider-string"></a>

## Create(IServiceProvider, string)

- Name: `Create(IServiceProvider, string)`
- Modifiers: `static`
- Returns: [AzureServiceBusEventSender](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.events.producers.azureservicebus/azureservicebuseventsender.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3836-merge.Sha.43dac66dc4646e81e05d387790949d6fce92e431/eventing/src/Events.Producers.AzureServiceBus/AzureServiceBusEventSender.cs#L33)

Makes the sender of a topic, which [TopicServiceCollectionExtensions.AddAzureServiceBusTopic(IServiceCollection, string)](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.events.producers.azureservicebus/topicservicecollectionextensions/methods.md#addazureservicebustopic-iservicecollection-string) registered.

```csharp
public sealed class AzureServiceBusEventSender
{
    public static AzureServiceBusEventSender Create(
        IServiceProvider services,
        string topic)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceProvider`)
  The application's services.
- `topic` (`string`)
  The topic's name.

## Returns

[AzureServiceBusEventSender](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.events.producers.azureservicebus/azureservicebuseventsender.md) -- The sender.

<a id="sendasync"></a>
<a id="sendasync-ireadonlylist-outgoingevent-cancellationtoken"></a>

## SendAsync(IReadOnlyList<OutgoingEvent>, CancellationToken)

- Name: `SendAsync(IReadOnlyList<OutgoingEvent>, CancellationToken)`
- Returns: `ValueTask<int>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3836-merge.Sha.43dac66dc4646e81e05d387790949d6fce92e431/eventing/src/Events.Producers.AzureServiceBus/AzureServiceBusEventSender.cs)

Sends as many of the events as one request to the broker can hold, from the first one on.

```csharp
public sealed class AzureServiceBusEventSender
{
    public ValueTask<int> SendAsync(
        IReadOnlyList<OutgoingEvent> events,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `events` (`IReadOnlyList<OutgoingEvent>`)
  The events, at least one, in the order they were saved. They all have the same name.
- `cancellationToken` (`CancellationToken`)
  The cancellation token.

## Returns

`ValueTask<int>` -- How many events the broker has taken, counted from the first; at least one.

## Exceptions

- `EventRefusedException` -- The first event itself can't be sent, now or later. Any other exception says nothing about the event: the broker can't be reached or isn't set up for it, and the event has to be sent again.
