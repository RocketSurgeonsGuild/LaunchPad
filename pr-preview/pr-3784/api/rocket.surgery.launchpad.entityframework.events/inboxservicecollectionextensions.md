# InboxServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.EntityFramework.Events](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.entityframework.events.md)
- Version: `2.0.1-pr.1659`
- Namespace: `Rocket.Surgery.LaunchPad.EntityFramework.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3784-merge.Sha.d5362c5a55bdd88df56417c1b69d0d0bdf1e37f1/eventing/src/EntityFramework.Events/InboxServiceCollectionExtensions.cs)

Registers the inbox of event hosts.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

public static class InboxServiceCollectionExtensions
{
    // ...
}
```

## Methods

- [AddInboxEvent(IServiceCollection, string, string)](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.entityframework.events/inboxservicecollectionextensions/methods.md#addinboxevent-iservicecollection-string-string) : `IServiceCollection` `extension` -- Handles an event an event host receives once: it is recorded in the inbox of `TContext` in the same transaction as the changes of its handler, and skipped when it is delivered again. It adds the inbox to that context's model, and what deletes old events from it ( `Events.IInboxCleaner`). The `Add{Host}` LaunchPad's analyzer writes for an event host over a broker calls it for each event the host receives, unless the host sets `Inbox = false`. Adding an event of a subscription again changes nothing.
