# InboxModelBuilderExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers.entityframework.md)
- Version: `2.0.1-pr.1590`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/eventing/src/Events.Consumers.EntityFramework/InboxModelBuilderExtensions.cs)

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

- [AddLaunchPadInbox(ModelBuilder)](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers.entityframework/inboxmodelbuilderextensions/methods.md#addlaunchpadinbox-modelbuilder) : `ModelBuilder` `extension` -- Adds the inbox to the model. A context whose event hosts send events has an outbox too, which `AddLaunchPadEvents` of `Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework` adds. The registration of an event host that receives does it for the host's `EntityFrameworkCore.DbContext`, so an application calls it in `OnModelCreating` only for a context that is made without its joints, such as one an `IDesignTimeDbContextFactory` in a library makes for migrations, or to keep the table while no event host uses it. Doing both changes nothing. Call it after a loop over all properties that changes how each `DateTimeOffset` is stored.
