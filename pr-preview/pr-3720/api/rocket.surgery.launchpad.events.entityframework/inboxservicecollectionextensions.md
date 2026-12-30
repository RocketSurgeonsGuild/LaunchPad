# InboxServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.EntityFramework](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events.entityframework.md)
- Version: `2.0.1-pr.1726`
- Namespace: `Rocket.Surgery.LaunchPad.Events.EntityFramework`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3720-merge.Sha.41e976c52f494648358101235d91c3e00a9bc2d3/eventing/src/Events.EntityFramework/InboxServiceCollectionExtensions.cs)

Registers the inbox of event hosts.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.EntityFramework;

public static class InboxServiceCollectionExtensions
{
    // ...
}
```

## Methods

- [AddInboxEvent(IServiceCollection, string, string)](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events.entityframework/inboxservicecollectionextensions/methods.md#addinboxevent-iservicecollection-string-string) : `IServiceCollection` `extension` -- Handles an event an event host receives once: it is recorded in the inbox of `TContext` in the same transaction as the changes of its handler, and skipped when it is delivered again. It adds the inbox to that context's model, and what deletes old events from it ( `Events.IInboxCleaner`). The `Add{Host}` LaunchPad's analyzer writes for an event host over a broker calls it for each event the host receives, unless the host sets `Inbox = false`. Adding an event of a subscription again changes nothing.
