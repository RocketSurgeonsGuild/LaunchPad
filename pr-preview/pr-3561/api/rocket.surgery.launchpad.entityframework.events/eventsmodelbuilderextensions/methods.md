# EventsModelBuilderExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.EntityFramework.Events](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.entityframework.events.md)
- Type: [EventsModelBuilderExtensions](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.entityframework.events/eventsmodelbuilderextensions.md)
- Kind: `Methods`
- Members: `1`

Adds the outbox to a model.

<a id="addlaunchpadevents"></a>
<a id="addlaunchpadevents-modelbuilder"></a>

## AddLaunchPadEvents(ModelBuilder)

- Name: `AddLaunchPadEvents(ModelBuilder)`
- Modifiers: `extension`
- Returns: `ModelBuilder`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3561-merge.Sha.416ab1e402a2409d00f7d15f7f9181e3a18ee2ca/src/EntityFramework.Events/EventsModelBuilderExtensions.cs#L21-L24)

Adds the outbox and its lease to the model. The registration of an event host does it for the host's `EntityFrameworkCore.DbContext`, so an application calls it in `OnModelCreating` only for a context that is made without its services, such as one an `IDesignTimeDbContextFactory` makes for migrations. Doing both changes nothing.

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
