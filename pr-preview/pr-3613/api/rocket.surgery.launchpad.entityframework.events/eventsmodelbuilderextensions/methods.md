# EventsModelBuilderExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.EntityFramework.Events](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.entityframework.events.md)
- Type: [EventsModelBuilderExtensions](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.entityframework.events/eventsmodelbuilderextensions.md)
- Kind: `Methods`
- Members: `1`

Adds the outbox and the inbox to a model.

<a id="addlaunchpadevents"></a>
<a id="addlaunchpadevents-modelbuilder"></a>

## AddLaunchPadEvents(ModelBuilder)

- Name: `AddLaunchPadEvents(ModelBuilder)`
- Modifiers: `extension`
- Returns: `ModelBuilder`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3613-merge.Sha.8e999efd5d3dc93e276ef0c00ab440f5e44aaa3c/src/EntityFramework.Events/EventsModelBuilderExtensions.cs#L24-L28)

Adds the outbox, its lease and the inbox to the model. The registration of an event host does it for the host's `EntityFrameworkCore.DbContext`, so an application calls it in `OnModelCreating` only for a context that is made without its joints, such as one an `IDesignTimeDbContextFactory` in a library makes for migrations; one in an application applies them with a `JointDbContextOptionsBuilder`. Doing both changes nothing. Call it after a loop over all properties that changes how each `DateTime` is stored: it takes such a rule off the times of its tables, and can't know of one that comes later.

```csharp
public static class EventsModelBuilderExtensions
{
    public static ModelBuilder AddLaunchPadEvents(
        this ModelBuilder modelBuilder)
    {
        // ...
    }
}
```

## Parameters

- `modelBuilder` (`ModelBuilder`)
  The model builder.

## Returns

`ModelBuilder` -- The model builder.
