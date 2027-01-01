# OutboxModelBuilderExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.entityframework.md)
- Version: `2.0.1-pr.1597`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/eventing/src/Events.Producers.EntityFramework/OutboxModelBuilderExtensions.cs)

Adds the outbox to a model.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

public static class OutboxModelBuilderExtensions
{
    // ...
}
```

## Methods

- [AddLaunchPadEvents(ModelBuilder)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.entityframework/outboxmodelbuilderextensions/methods.md#addlaunchpadevents-modelbuilder) : `ModelBuilder` `extension` -- Adds the outbox and its lease to the model. A context whose event hosts receive events has an inbox, which `AddLaunchPadInbox` of `Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework` adds. The registration of an event host that sends does it for the host's `EntityFrameworkCore.DbContext`, so an application calls it in `OnModelCreating` only for a context that is made without its joints, such as one an `IDesignTimeDbContextFactory` in a library makes for migrations; one in an application applies them with a `JointDbContextOptionsBuilder`. Doing both changes nothing. Call it after a loop over all properties that changes how each `DateTimeOffset` is stored: it takes such a rule off the times of its tables, and can't know of one that comes later.
