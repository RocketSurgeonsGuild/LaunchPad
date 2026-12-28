# OutboxServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.EntityFramework.Events](/LaunchPad/pr-preview/pr-3552/api/rocket.surgery.launchpad.entityframework.events.md)
- Type: [OutboxServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3552/api/rocket.surgery.launchpad.entityframework.events/outboxservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers the outbox of event hosts.

<a id="addoutboxevent"></a>
<a id="addoutboxevent-iservicecollection-string-string-func-iserviceprovider-ieventsender"></a>

## AddOutboxEvent(IServiceCollection, string, string, Func<IServiceProvider, IEventSender>)

- Name: `AddOutboxEvent(IServiceCollection, string, string, Func<IServiceProvider, IEventSender>)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3552-merge.Sha.937cd0d828b6f765016a96b8afe8fe4963f8720d/src/EntityFramework.Events/OutboxServiceCollectionExtensions.cs#L35-L57)

Keeps an event an event host lists in the outbox of `TContext`, adds the outbox to that context's model, and registers what sends it ( `Events.IOutboxSender`). The `Add{Host}` LaunchPad's analyzer writes for an event host over a broker calls it for each event the host lists. Adding an event of a host again changes nothing.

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
