# EventsModelBuilderExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.EntityFramework.Events](/LaunchPad/pr-preview/pr-3600/api/rocket.surgery.launchpad.entityframework.events.md)
- Version: `2.0.1-pr.1484`
- Namespace: `Rocket.Surgery.LaunchPad.EntityFramework.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3600-merge.Sha.db8199e600c78e939d7006d23346e6117fbca7ba/src/EntityFramework.Events/EventsModelBuilderExtensions.cs)

Adds the outbox and the inbox to a model.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

public static class EventsModelBuilderExtensions
{
    // ...
}
```

## Methods

- [AddLaunchPadEvents(ModelBuilder)](/LaunchPad/pr-preview/pr-3600/api/rocket.surgery.launchpad.entityframework.events/eventsmodelbuilderextensions/methods.md#addlaunchpadevents-modelbuilder) : `ModelBuilder` `extension` -- Adds the outbox, its lease and the inbox to the model. The registration of an event host does it for the host's `EntityFrameworkCore.DbContext`, so an application calls it in `OnModelCreating` only for a context that is made without its joints, such as one an `IDesignTimeDbContextFactory` in a library makes for migrations; one in an application applies them with a `JointDbContextOptionsBuilder`. Doing both changes nothing.
