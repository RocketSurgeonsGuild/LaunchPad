# OutboxServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.entityframework.md)
- Type: [OutboxServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.entityframework/outboxservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers the outbox of event hosts.

<a id="addoutboxevents"></a>
<a id="addoutboxevents-iservicecollection-eventhostmetadata-func-iserviceprovider-eventlisting-ieventsender"></a>

## AddOutboxEvents(IServiceCollection, EventHostMetadata, Func<IServiceProvider, EventListing, IEventSender>)

- Name: `AddOutboxEvents(IServiceCollection, EventHostMetadata, Func<IServiceProvider, EventListing, IEventSender>)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/eventing/src/Events.Producers.EntityFramework/OutboxServiceCollectionExtensions.cs#L35-L55)

Keeps the events an event host sends in the outbox of `TContext`, adds the outbox to that context's model, and registers what sends each event ( `Events.IOutboxSender`). The `Add{Host}` LaunchPad's analyzer writes for an event host over a broker calls it, once for each host.

```csharp
public static class OutboxServiceCollectionExtensions
{
    public static IServiceCollection AddOutboxEvents<TContext>(
        this IServiceCollection services,
        EventHostMetadata host,
        Func<IServiceProvider, EventListing, IEventSender> sender)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceCollection`)
  The service collection.
- `host` (`EventHostMetadata`)
  The event host. Its full name is stored with each event, and so is the event's name, so what is in the outbox needs them to be sent.
- `sender` (`Func<IServiceProvider, EventListing, IEventSender>`)
  Makes what sends one of the host's events. It is called once for each.

## Returns

`IServiceCollection` -- The service collection.

## Exceptions

- `InvalidOperationException` -- The host was added already, or another context of the same name has an outbox.

## Remarks

The outbox has the name of the context's type, without its namespace: `Events.IRefusedEvents`, the health check and the metrics know it by that.
