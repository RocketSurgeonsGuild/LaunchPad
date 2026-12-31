# EventsModelBuilderExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.EntityFramework](/LaunchPad/pr-preview/pr-3833/api/rocket.surgery.launchpad.events.entityframework.md)
- Version: `2.0.1-pr.1575`
- Namespace: `Rocket.Surgery.LaunchPad.Events.EntityFramework`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3833-merge.Sha.f9f328a32093f2d7541f02a3c89d24434b1da161/eventing/src/Events.EntityFramework/EventsModelBuilderExtensions.cs)

Adds the outbox and the inbox to a model.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.EntityFramework;

public static class EventsModelBuilderExtensions
{
    // ...
}
```

## Methods

- [AddLaunchPadEvents(ModelBuilder)](/LaunchPad/pr-preview/pr-3833/api/rocket.surgery.launchpad.events.entityframework/eventsmodelbuilderextensions/methods.md#addlaunchpadevents-modelbuilder) : `ModelBuilder` `extension` -- Adds the outbox, its lease and the inbox to the model. The registration of an event host does it for the host's `EntityFrameworkCore.DbContext`, so an application calls it in `OnModelCreating` only for a context that is made without its joints, such as one an `IDesignTimeDbContextFactory` in a library makes for migrations; one in an application applies them with a `JointDbContextOptionsBuilder`. Doing both changes nothing. Call it after a loop over all properties that changes how each `DateTime` is stored: it takes such a rule off the times of its tables, and can't know of one that comes later.
