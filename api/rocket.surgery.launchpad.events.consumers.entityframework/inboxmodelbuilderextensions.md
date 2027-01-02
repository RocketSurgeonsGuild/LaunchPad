# InboxModelBuilderExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.entityframework.md)
- Version: `2.0.1-beta.754`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.825fcb52bee50537c7a0aacb38b069ce43cd4e6c/eventing/src/Events.Consumers.EntityFramework/InboxModelBuilderExtensions.cs)

Adds the inbox to a model.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;

public static class InboxModelBuilderExtensions
{
    // ...
}
```

## Methods

- [AddLaunchPadInbox(ModelBuilder)](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.entityframework/inboxmodelbuilderextensions/methods.md#addlaunchpadinbox-modelbuilder) : `ModelBuilder` `extension` -- Adds the inbox to the model. A context whose event hosts send events has an outbox too, which `AddLaunchPadEvents` of `Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework` adds. The registration of an event host that receives does it for the host's `EntityFrameworkCore.DbContext`, so an application calls it in `OnModelCreating` only for a context that is made without its joints, such as one an `IDesignTimeDbContextFactory` in a library makes for migrations, or to keep the table while no event host uses it. Doing both changes nothing. Call it after a loop over all properties that changes how each `DateTimeOffset` is stored.
