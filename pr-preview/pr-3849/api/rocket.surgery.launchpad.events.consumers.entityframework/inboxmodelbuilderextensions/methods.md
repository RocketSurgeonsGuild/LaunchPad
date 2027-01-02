# InboxModelBuilderExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers.entityframework.md)
- Type: [InboxModelBuilderExtensions](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers.entityframework/inboxmodelbuilderextensions.md)
- Kind: `Methods`
- Members: `1`

Adds the inbox to a model.

<a id="addlaunchpadinbox"></a>
<a id="addlaunchpadinbox-modelbuilder"></a>

## AddLaunchPadInbox(ModelBuilder)

- Name: `AddLaunchPadInbox(ModelBuilder)`
- Modifiers: `extension`
- Returns: `ModelBuilder`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/eventing/src/Events.Consumers.EntityFramework/InboxModelBuilderExtensions.cs#L22-L25)

Adds the inbox to the model. A context whose event hosts send events has an outbox too, which `AddLaunchPadEvents` of `Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework` adds. The registration of an event host that receives does it for the host's `EntityFrameworkCore.DbContext`, so an application calls it in `OnModelCreating` only for a context that is made without its joints, such as one an `IDesignTimeDbContextFactory` in a library makes for migrations, or to keep the table while no event host uses it. Doing both changes nothing. Call it after a loop over all properties that changes how each `DateTimeOffset` is stored.

```csharp
public static class InboxModelBuilderExtensions
{
    public static ModelBuilder AddLaunchPadInbox(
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
