# EventsModelBuilderExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.EntityFramework.Events](/LaunchPad/pr-preview/pr-3571/api/rocket.surgery.launchpad.entityframework.events.md)
- Version: `2.0.1-pr.1462`
- Namespace: `Rocket.Surgery.LaunchPad.EntityFramework.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3571-merge.Sha.6a4353e04eab6c3d4821c55ee588d8a04d8069aa/src/EntityFramework.Events/EventsModelBuilderExtensions.cs)

Adds the outbox to a model.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

public static class EventsModelBuilderExtensions
{
    // ...
}
```

## Methods

- [AddLaunchPadEvents(ModelBuilder)](/LaunchPad/pr-preview/pr-3571/api/rocket.surgery.launchpad.entityframework.events/eventsmodelbuilderextensions/methods.md#addlaunchpadevents-modelbuilder) : `ModelBuilder` `extension` -- Adds the outbox and its lease to the model. The registration of an event host does it for the host's `EntityFrameworkCore.DbContext`, so an application calls it in `OnModelCreating` only for a context that is made without its joints, such as one an `IDesignTimeDbContextFactory` in a library makes for migrations; one in an application applies them with a `JointDbContextOptionsBuilder`. Doing both changes nothing.
