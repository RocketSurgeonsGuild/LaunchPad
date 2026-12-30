# Rocket.Surgery.LaunchPad.Events.EntityFramework

- Package: `Rocket.Surgery.LaunchPad.Events.EntityFramework`
- Version: `2.0.1-pr.1717`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3719-merge.Sha.d3fea9372b964d45066415e88b2e4ad8ddd801dc/eventing/src/Events.EntityFramework)
- NuGet: [Rocket.Surgery.LaunchPad.Events.EntityFramework](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.EntityFramework)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.EntityFramework

- [EventsDatabaseOptions](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events.entityframework/eventsdatabaseoptions.md) -- `class` `sealed` -- How the outbox and the inbox treat the database of a DbContext.
- [EventsModelBuilderExtensions](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events.entityframework/eventsmodelbuilderextensions.md) -- `class` `static` -- Adds the outbox and the inbox to a model.
- [InboxServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events.entityframework/inboxservicecollectionextensions.md) -- `class` `static` -- Registers the inbox of event hosts.
- [OutboxLease](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events.entityframework/outboxlease.md) -- `class` `sealed` -- The one row that says which instance of the application sends the outbox, and until when. The sender inserts it when it is missing: a row seeded by the model would be in every migration.
- [OutboxServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.events.entityframework/outboxservicecollectionextensions.md) -- `class` `static` -- Registers the outbox of event hosts.
