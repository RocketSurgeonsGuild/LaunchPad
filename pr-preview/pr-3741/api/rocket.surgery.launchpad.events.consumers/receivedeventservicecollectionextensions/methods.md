# ReceivedEventServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [ReceivedEventServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.events.consumers/receivedeventservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers what validates the events an application receives.

<a id="addreceivedevent"></a>
<a id="addreceivedevent-iservicecollection"></a>

## AddReceivedEvent(IServiceCollection)

- Name: `AddReceivedEvent(IServiceCollection)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3741-merge.Sha.8c3b9748e0b07dcc6e84121791d58b9e6141b453/eventing/src/Events.Consumers/ReceivedEventServiceCollectionExtensions.cs#L30-L39)

Registers the validator of a received request, which validates its event, and what rejects an invalid one. The `Add{Host}` LaunchPad's analyzer writes for an event host calls it for each event the host receives. Adding one again changes nothing.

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
