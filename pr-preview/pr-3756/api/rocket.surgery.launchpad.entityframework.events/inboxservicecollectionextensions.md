# InboxServiceCollectionExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.EntityFramework.Events](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.entityframework.events.md)
- Version: `2.0.1-pr.1715`
- Namespace: `Rocket.Surgery.LaunchPad.EntityFramework.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3756-merge.Sha.64b670a876bf3f9324aeb5b0ae80c9534bccc3fd/eventing/src/EntityFramework.Events/InboxServiceCollectionExtensions.cs)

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

- [AddInboxEvent(IServiceCollection, string, string)](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.entityframework.events/inboxservicecollectionextensions/methods.md#addinboxevent-iservicecollection-string-string) : `IServiceCollection` `extension` -- Handles an event an event host receives once: it is recorded in the inbox of `TContext` in the same transaction as the changes of its handler, and skipped when it is delivered again. It adds the inbox to that context's model, and what deletes old events from it ( `Events.IInboxCleaner`). The `Add{Host}` LaunchPad's analyzer writes for an event host over a broker calls it for each event the host receives, unless the host sets `Inbox = false`. Adding an event of a subscription again changes nothing.
