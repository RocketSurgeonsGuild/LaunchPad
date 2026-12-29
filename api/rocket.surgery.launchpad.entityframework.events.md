# Rocket.Surgery.LaunchPad.EntityFramework.Events

- Package: `Rocket.Surgery.LaunchPad.EntityFramework.Events`
- Version: `2.0.1-beta.630`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.main.Sha.fffca83967bed3a024d332abb1c02392405f8b7f/src/EntityFramework.Events)
- NuGet: [Rocket.Surgery.LaunchPad.EntityFramework.Events](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.EntityFramework.Events)

## Namespaces

### Rocket.Surgery.LaunchPad.EntityFramework.Events

- [EventsModelBuilderExtensions](/LaunchPad/api/rocket.surgery.launchpad.entityframework.events/eventsmodelbuilderextensions.md) -- `class` `static` -- Adds the outbox to a model.
- [OutboxLease](/LaunchPad/api/rocket.surgery.launchpad.entityframework.events/outboxlease.md) -- `class` `sealed` -- The one row that says which instance of the application sends the outbox, and until when. The sender inserts it when it is missing: a row seeded by the model would be in every migration.
- [OutboxServiceCollectionExtensions](/LaunchPad/api/rocket.surgery.launchpad.entityframework.events/outboxservicecollectionextensions.md) -- `class` `static` -- Registers the outbox of event hosts.
