# Rocket.Surgery.LaunchPad.EntityFramework.Events

- Package: `Rocket.Surgery.LaunchPad.EntityFramework.Events`
- Version: `2.0.1-pr.1771`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3795-merge.Sha.98cb47ffbc57ffe88706ddbf4ab14dd180fe3c7f/eventing/src/EntityFramework.Events)
- NuGet: [Rocket.Surgery.LaunchPad.EntityFramework.Events](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.EntityFramework.Events)

## Namespaces

### Rocket.Surgery.LaunchPad.EntityFramework.Events

- [EventsDatabaseOptions](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.entityframework.events/eventsdatabaseoptions.md) -- `class` `sealed` -- How the outbox and the inbox treat the database of a DbContext.
- [EventsModelBuilderExtensions](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.entityframework.events/eventsmodelbuilderextensions.md) -- `class` `static` -- Adds the outbox and the inbox to a model.
- [InboxServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.entityframework.events/inboxservicecollectionextensions.md) -- `class` `static` -- Registers the inbox of event hosts.
- [OutboxLease](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.entityframework.events/outboxlease.md) -- `class` `sealed` -- The one row that says which instance of the application sends the outbox, and until when. The sender inserts it when it is missing: a row seeded by the model would be in every migration.
- [OutboxServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.entityframework.events/outboxservicecollectionextensions.md) -- `class` `static` -- Registers the outbox of event hosts.
