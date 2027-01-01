# The event packages are split by direction, and an application that only sends has no mediator

LaunchPad's events come in packages that say what an application does with events: send them, receive them, or both. Three packages know no technology. `Events.Producers` publishes, `Events.Consumers` receives, and `Events` has what both share, such as the description of an event host and the traces. It has nothing of an inbox: its row, its options and what cleans it are in `Events.Consumers`. A technology that works in both directions has a base package and one package for each direction. One that works in a single direction has that direction in its name.

All names start with `Rocket.Surgery.LaunchPad.`:

| Technology                                      | Shared by both directions | Sending                             | Receiving                                         |
| ----------------------------------------------- | ------------------------- | ----------------------------------- | ------------------------------------------------- |
| None                                            | `Events`                  | `Events.Producers`                  | `Events.Consumers`                                |
| Entity Framework Core: the outbox and the inbox | `Events.EntityFramework`  | `Events.Producers.EntityFramework`  | `Events.Consumers.EntityFramework`                |
| Azure Service Bus                               | `Events.AzureServiceBus`  | `Events.Producers.AzureServiceBus`  | `Events.Consumers.AzureServiceBus`                |
| Azure Service Bus triggers of Azure Functions   |                           |                                     | `Events.Consumers.AzureServiceBus.AzureFunctions` |
| SignalR                                         |                           | `Events.Producers.SignalR`          |                                                   |
| Server-sent events                              |                           | `Events.Producers.ServerSentEvents` |                                                   |
| Azure Functions: a timer for outbox or inbox    |                           | `Events.Producers.AzureFunctions`   | `Events.Consumers.AzureFunctions`                 |
| AsyncAPI documents                              | `Events.AsyncApi`         |                                     |                                                   |

## Why by direction

Receiving needs Keryx, as a received event is handled by a request handler ([ADR-0019](0019-events-are-declared-on-event-hosts.md)). A reference to Keryx is not free: it makes every executable that has it a mediator's host, with the behaviors LaunchPad writes into one. An application that only sends should have none of that. So Keryx is a dependency of `Events.Consumers`, which every other package that receives references, and **no base package and nothing with `Producers` in its name reaches Keryx**, directly or through another package.

A reference also becomes readable. `Events.Producers.AzureServiceBus` in a project file says that the application sends and doesn't receive.

## The rules

- **A name has the feature first and the technology last**, with the direction between them where a package has one.
- **References go toward `Events`.** A package of one direction references the base package of its technology and the package of its direction without a technology. Nothing for producers references anything for consumers, or the other way around. That holds for Entity Framework Core too: each direction maps its own tables, and the base package knows neither, so an application that receives through the inbox gets nothing that sends.
- **A base package shares its internals with the packages of its two directions**, as the outbox and the inbox use the same transaction, model and connection. The three are released together, and each direction depends on exactly its own version of the base package.
- **The namespace of a package is its ID, except for the three without a technology.** They share `Rocket.Surgery.LaunchPad.Events`, where the attributes of an event host are too, so application code doesn't change when a type moves between them.
- **An application references the packages of its transports**, and gets the others through them. A library that publishes events and has no event host references `Events.Producers`.

`PackageRules` in `foundation/test/Repository.Tests` has what each package may bring, and `PackageArchitectureTests` fails for a reference or a namespace that breaks one.

## Considered options

- **One package for all events.** Every application would get Keryx and all that sending or receiving needs.
- **Keryx in a package of its own** (`Events.Keryx`), so that `Events.Consumers` has no mediator. Rejected: receiving without Keryx is not something LaunchPad offers, so nobody would reference `Events.Consumers` without it. It would be a name to learn that says nothing about direction.
- **One package for each technology**, without a split. The outbox and the inbox would then come together, and with the inbox either Keryx or a seam in the middle of one package.
- **No base packages**, with the shared code compiled into both directions. An application that sends and receives over one `DbContext` would have two copies of the code that decides when its events are committed.

## Consequences

- There are more packages, and an application that sends and receives over Azure Service Bus with an outbox and an inbox has nine of them. It names few itself, as the LaunchPad SDK adds most.
- An application that only sends has no inbox table, and one that only receives no outbox tables, as the package of each direction adds its own to the model. Starting to send or to receive needs a migration, and so does stopping, which drops the tables. The check of the database writes a row to a table of either. A handler that publishes needs an event host that sends, and with it the outbox.
- A timer in Azure Functions is one package for the outbox and one for the inbox, so an application that sends from there gets no mediator.
- The packages of events were never published before 2.0, so no old name is kept.
