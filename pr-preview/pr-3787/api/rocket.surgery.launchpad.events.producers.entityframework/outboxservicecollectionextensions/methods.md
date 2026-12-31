# OutboxServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers.entityframework.md)
- Type: [OutboxServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.events.producers.entityframework/outboxservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers the outbox of event hosts.

<a id="addoutboxevent"></a>
<a id="addoutboxevent-iservicecollection-string-string-func-iserviceprovider-ieventsender"></a>

## AddOutboxEvent(IServiceCollection, string, string, Func<IServiceProvider, IEventSender>)

- Name: `AddOutboxEvent(IServiceCollection, string, string, Func<IServiceProvider, IEventSender>)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.c595880d89d2626669e342618b94c00ad97015ac/eventing/src/Events.Producers.EntityFramework/OutboxServiceCollectionExtensions.cs#L35-L58)

Keeps an event an event host lists in the outbox of `TContext`, adds the outbox to that context's model, pushes the events that go to connected clients once that context's changes are committed, and registers what sends it ( `Events.IOutboxSender`). The `Add{Host}` LaunchPad's analyzer writes for an event host over a broker calls it for each event the host lists. Adding an event of a host again changes nothing.

```csharp
public static class OutboxServiceCollectionExtensions
{
    public static IServiceCollection AddOutboxEvent<TContext, TEvent>(
        this IServiceCollection services,
        string eventHost,
        string eventName,
        Func<IServiceProvider, IEventSender> sender)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceCollection`)
  The service collection.
- `eventHost` (`string`)
  The full name of the event host. It is stored with the event, so what is in the outbox needs it to be sent.
- `eventName` (`string`)
  The event's name on the wire, which is stored too.
- `sender` (`Func<IServiceProvider, IEventSender>`)
  Makes what sends the event. It is called once.

## Returns

`IServiceCollection` -- The service collection.
