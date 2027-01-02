# Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework

- Package: `Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework`
- Version: `2.0.1-pr.1591`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/eventing/src/Events.Producers.EntityFramework)
- NuGet: [Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework

- [OutboxLease](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.entityframework/outboxlease.md) -- `class` `sealed` -- The one row that says which instance of the application sends the outbox, and until when. The sender inserts it when it is missing: a row seeded by the model would be in every migration.
- [OutboxModelBuilderExtensions](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.entityframework/outboxmodelbuilderextensions.md) -- `class` `static` -- Adds the outbox to a model.
- [OutboxServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.entityframework/outboxservicecollectionextensions.md) -- `class` `static` -- Registers the outbox of event hosts.
