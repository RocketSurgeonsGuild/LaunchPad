# ReceivedEventServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3832/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [ReceivedEventServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3832/api/rocket.surgery.launchpad.events.consumers/receivedeventservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers what validates the events an application receives, and what says that one was delivered.

<a id="addreceivedevent"></a>
<a id="addreceivedevent-iservicecollection"></a>

## AddReceivedEvent(IServiceCollection)

- Name: `AddReceivedEvent(IServiceCollection)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3832-merge.Sha.4a22a25bc9681faa9dfdd1a0726ff65176030c8d/eventing/src/Events.Consumers/ReceivedEventServiceCollectionExtensions.cs#L31-L42)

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
