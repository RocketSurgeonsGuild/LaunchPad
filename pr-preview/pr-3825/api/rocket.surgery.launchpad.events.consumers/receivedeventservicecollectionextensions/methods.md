# ReceivedEventServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [ReceivedEventServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.consumers/receivedeventservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers what validates the events an application receives, and what says that one was delivered.

<a id="addreceivedevent"></a>
<a id="addreceivedevent-iservicecollection"></a>

## AddReceivedEvent(IServiceCollection)

- Name: `AddReceivedEvent(IServiceCollection)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3825-merge.Sha.2eb4aa6ca855bf890d6ced35911f5ed6ac3b9f27/eventing/src/Events.Consumers/ReceivedEventServiceCollectionExtensions.cs#L31-L42)

Registers the validator of a received request, which validates its event, what rejects an invalid one, and the `Foundation.IDeliveries` that tells a delivered event from one that something else sends. The `Add{Host}` LaunchPad's analyzer writes for an event host calls it for each event the host receives. Adding one again changes nothing.

```csharp
public static class ReceivedEventServiceCollectionExtensions
{
    public static IServiceCollection AddReceivedEvent<TEvent, TRequest>(
        this IServiceCollection services)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceCollection`)
  The service collection.

## Returns

`IServiceCollection` -- The service collection.
