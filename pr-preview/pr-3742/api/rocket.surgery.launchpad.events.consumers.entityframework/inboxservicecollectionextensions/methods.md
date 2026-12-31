# InboxServiceCollectionExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.events.consumers.entityframework.md)
- Type: [InboxServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.events.consumers.entityframework/inboxservicecollectionextensions.md)
- Kind: `Methods`
- Members: `1`

Registers the inbox of event hosts.

<a id="addinboxevent"></a>
<a id="addinboxevent-iservicecollection-string-string"></a>

## AddInboxEvent(IServiceCollection, string, string)

- Name: `AddInboxEvent(IServiceCollection, string, string)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3742-merge.Sha.e5783604320422aeda43c28a134365191ac04a5b/eventing/src/Events.Consumers.EntityFramework/InboxServiceCollectionExtensions.cs#L33-L57)

Handles an event an event host receives once: it is recorded in the inbox of `TContext` in the same transaction as the changes of its handler, and skipped when it is delivered again. It adds the inbox to that context's model, and what deletes old events from it ( `Events.IInboxCleaner`). The `Add{Host}` LaunchPad's analyzer writes for an event host over a broker calls it for each event the host receives, unless the host sets `Inbox = false`. Adding an event of a subscription again changes nothing.

```csharp
public static class InboxServiceCollectionExtensions
{
    public static IServiceCollection AddInboxEvent<TContext, TRequest>(
        this IServiceCollection services,
        string subscription,
        string eventName)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceCollection`)
  The service collection.
- `subscription` (`string`)
  The subscription the event is received from. It is stored with the event.
- `eventName` (`string`)
  The event's name on the wire, which is stored too.

## Returns

`IServiceCollection` -- The service collection.
