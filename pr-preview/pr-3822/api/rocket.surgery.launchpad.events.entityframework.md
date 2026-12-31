# Rocket.Surgery.LaunchPad.Events.EntityFramework

- Package: `Rocket.Surgery.LaunchPad.Events.EntityFramework`
- Version: `2.0.1-pr.1551`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3822-merge.Sha.e1b0382b3c2a949a595a9651377586c9d44e6118/eventing/src/Events.EntityFramework)
- NuGet: [Rocket.Surgery.LaunchPad.Events.EntityFramework](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.EntityFramework)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.EntityFramework

- [EventsDatabaseOptions](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.entityframework/eventsdatabaseoptions.md) -- `class` `sealed` -- How the outbox and the inbox treat the database of a DbContext.
- [EventsModelBuilderExtensions](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.entityframework/eventsmodelbuilderextensions.md) -- `class` `static` -- Adds the outbox and the inbox to a model.
- [OutboxLease](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.entityframework/outboxlease.md) -- `class` `sealed` -- The one row that says which instance of the application sends the outbox, and until when. The sender inserts it when it is missing: a row seeded by the model would be in every migration.
