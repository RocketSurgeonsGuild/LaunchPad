# Rocket.Surgery.LaunchPad.EntityFramework.Events

- Package: `Rocket.Surgery.LaunchPad.EntityFramework.Events`
- Version: `2.0.1-pr.1463`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3537-merge.Sha.12d4759fea9fc204b51e4bc86d614f1fb1b47239/src/EntityFramework.Events)
- NuGet: [Rocket.Surgery.LaunchPad.EntityFramework.Events](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.EntityFramework.Events)

## Namespaces

### Rocket.Surgery.LaunchPad.EntityFramework.Events

- [EventsModelBuilderExtensions](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/eventsmodelbuilderextensions.md) -- `class` `static` -- Adds the outbox to a model.
- [OutboxLease](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxlease.md) -- `class` `sealed` -- The one row that says which instance of the application sends the outbox, and until when. The sender inserts it when it is missing: a row seeded by the model would be in every migration.
- [OutboxMessage](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxmessage.md) -- `class` `sealed` -- An event in the outbox: a row that is saved with the application's changes, and deleted once the event is sent.
- [OutboxOptions](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxoptions.md) -- `class` `sealed` -- How the outbox is sent.
- [OutboxServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxservicecollectionextensions.md) -- `class` `static` -- Registers the outbox of event hosts.
