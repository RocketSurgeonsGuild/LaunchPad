# EventsModelBuilderExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.EntityFramework.Events](/LaunchPad/pr-preview/pr-3598/api/rocket.surgery.launchpad.entityframework.events.md)
- Type: [EventsModelBuilderExtensions](/LaunchPad/pr-preview/pr-3598/api/rocket.surgery.launchpad.entityframework.events/eventsmodelbuilderextensions.md)
- Kind: `Methods`
- Members: `1`

Adds the outbox and the inbox to a model.

<a id="addlaunchpadevents"></a>
<a id="addlaunchpadevents-modelbuilder"></a>

## AddLaunchPadEvents(ModelBuilder)

- Name: `AddLaunchPadEvents(ModelBuilder)`
- Modifiers: `extension`
- Returns: `ModelBuilder`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3598-merge.Sha.a8aec25d86a51cdcb8b5a1ee4cb44ff3ceb4cf8d/src/EntityFramework.Events/EventsModelBuilderExtensions.cs#L22-L25)

Adds the outbox, its lease and the inbox to the model. The registration of an event host does it for the host's `EntityFrameworkCore.DbContext`, so an application calls it in `OnModelCreating` only for a context that is made without its joints, such as one an `IDesignTimeDbContextFactory` in a library makes for migrations; one in an application applies them with a `JointDbContextOptionsBuilder`. Doing both changes nothing.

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
