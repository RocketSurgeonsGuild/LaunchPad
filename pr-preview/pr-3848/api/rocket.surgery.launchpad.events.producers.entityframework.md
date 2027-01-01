# Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework

- Package: `Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework`
- Version: `2.0.1-pr.1597`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/eventing/src/Events.Producers.EntityFramework)
- NuGet: [Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework

- [OutboxLease](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.entityframework/outboxlease.md) -- `class` `sealed` -- The one row that says which instance of the application sends the outbox, and until when. The sender inserts it when it is missing: a row seeded by the model would be in every migration.
- [OutboxModelBuilderExtensions](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.entityframework/outboxmodelbuilderextensions.md) -- `class` `static` -- Adds the outbox to a model.
- [OutboxServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.entityframework/outboxservicecollectionextensions.md) -- `class` `static` -- Registers the outbox of event hosts.
