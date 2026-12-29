# Rocket.Surgery.LaunchPad.EntityFramework.Events

- Package: `Rocket.Surgery.LaunchPad.EntityFramework.Events`
- Version: `2.0.1-pr.1484`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3600-merge.Sha.db8199e600c78e939d7006d23346e6117fbca7ba/src/EntityFramework.Events)
- NuGet: [Rocket.Surgery.LaunchPad.EntityFramework.Events](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.EntityFramework.Events)

## Namespaces

### Rocket.Surgery.LaunchPad.EntityFramework.Events

- [EventsModelBuilderExtensions](/LaunchPad/pr-preview/pr-3600/api/rocket.surgery.launchpad.entityframework.events/eventsmodelbuilderextensions.md) -- `class` `static` -- Adds the outbox and the inbox to a model.
- [InboxServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3600/api/rocket.surgery.launchpad.entityframework.events/inboxservicecollectionextensions.md) -- `class` `static` -- Registers the inbox of event hosts.
- [OutboxLease](/LaunchPad/pr-preview/pr-3600/api/rocket.surgery.launchpad.entityframework.events/outboxlease.md) -- `class` `sealed` -- The one row that says which instance of the application sends the outbox, and until when. The sender inserts it when it is missing: a row seeded by the model would be in every migration.
- [OutboxServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3600/api/rocket.surgery.launchpad.entityframework.events/outboxservicecollectionextensions.md) -- `class` `static` -- Registers the outbox of event hosts.
