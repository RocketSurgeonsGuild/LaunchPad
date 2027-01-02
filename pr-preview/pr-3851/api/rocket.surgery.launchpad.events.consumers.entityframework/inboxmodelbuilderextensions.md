# InboxModelBuilderExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers.entityframework.md)
- Version: `2.0.1-pr.1617`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3851-merge.Sha.226f54c1c0a42358722f3da7bcb37220b212a947/eventing/src/Events.Consumers.EntityFramework/InboxModelBuilderExtensions.cs)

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

- [AddLaunchPadInbox(ModelBuilder)](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers.entityframework/inboxmodelbuilderextensions/methods.md#addlaunchpadinbox-modelbuilder) : `ModelBuilder` `extension` -- Adds the inbox to the model. A context whose event hosts send events has an outbox too, which `AddLaunchPadEvents` of `Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework` adds. The registration of an event host that receives does it for the host's `EntityFrameworkCore.DbContext`, so an application calls it in `OnModelCreating` only for a context that is made without its joints, such as one an `IDesignTimeDbContextFactory` in a library makes for migrations, or to keep the table while no event host uses it. Doing both changes nothing. Call it after a loop over all properties that changes how each `DateTimeOffset` is stored.
