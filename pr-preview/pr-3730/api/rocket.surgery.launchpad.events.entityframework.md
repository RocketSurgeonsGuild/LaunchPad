# Rocket.Surgery.LaunchPad.Events.EntityFramework

- Package: `Rocket.Surgery.LaunchPad.Events.EntityFramework`
- Version: `2.0.1-pr.1760`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3730-merge.Sha.7a6c757b4eaeae18096e9a0a35d2b7a6ec1a9982/eventing/src/Events.EntityFramework)
- NuGet: [Rocket.Surgery.LaunchPad.Events.EntityFramework](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.EntityFramework)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.EntityFramework

- [EventsDatabaseOptions](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.events.entityframework/eventsdatabaseoptions.md) -- `class` `sealed` -- How the outbox and the inbox treat the database of a DbContext.
- [EventsModelBuilderExtensions](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.events.entityframework/eventsmodelbuilderextensions.md) -- `class` `static` -- Adds the outbox and the inbox to a model.
- [OutboxLease](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.events.entityframework/outboxlease.md) -- `class` `sealed` -- The one row that says which instance of the application sends the outbox, and until when. The sender inserts it when it is missing: a row seeded by the model would be in every migration.
