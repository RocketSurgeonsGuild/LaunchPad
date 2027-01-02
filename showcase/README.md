# The LaunchPad showcase

A small space programme that uses every LaunchPad library and SDK the way an application outside this repository does: from packed
packages, with its own solution (`Showcase.slnx`), its own `global.json` and its own package versions. A restore packs LaunchPad at
`0.0.0-showcase` into `artifacts/nuget-showcase` when the packed sources have changed (`build/Pack.targets`), so a change to a LaunchPad
package is in the showcase with the next build.

The factory builds boosters and payloads and sends them to the launch site. The launch site plans launches and mounts a payload on a
booster. The control room launches at the planned time, flies the rocket (the flight is simulated) and says where it is, and the
dashboard shows all of it.

## Run it

It needs Docker, the Aspire CLI and, for the mission archive, the Azure Functions Core Tools. `mise install` has the first two, and
`MISE_ENV=functions mise install` the third.

```sh
mise run showcase:pack   # packs LaunchPad when it changed; the other two do it first
mise run showcase        # aspire run, in showcase/src/Showcase.AppHost
mise run showcase:test   # one mission through every service, in containers
```

The AppHost makes everything the applications need before they start: a PostgreSQL server with a database for each service, Valkey,
[Floci's Azure emulator](https://floci.io/floci-az/) with every Service Bus topic and subscription (`ServiceBus.cs`), and Zitadel with
the project, its roles, the applications and three users (`Identity.cs`). Sign in to the dashboard as `director`, `planner` or
`observer`, each with the password `Showcase1!`.

## The applications

| Project                     | What it is                                                                                           | What it shows                                                                                                   |
| --------------------------- | ---------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------- |
| `Showcase.Factory`          | gRPC, code-first: the parts inventory, and orders for boosters and payloads                          | Generated gRPC services, domain primitives, validation, the outbox                                              |
| `Showcase.LaunchSite`       | HTTP with OpenAPI: the inventory, and planning, changing and cancelling launches                     | Minimal API hosts, union responses, entity tags, idempotency keys, pages, the inbox and the outbox, FusionCache |
| `Showcase.ControlRoom`      | GraphQL, and the positions of rockets over server-sent events and SignalR                            | HotChocolate, both push transports, received and sent events                                                    |
| `Showcase.Dashboard`        | Blazor Server, the backend for the frontend of all three                                             | Chirograph, StrawberryShake and gRPC clients, sign-in, the live pages                                           |
| `Showcase.Dashboard.Client` | The map, a WebAssembly page of the dashboard                                                         | The Blazor WebAssembly SDK, a stream relayed by the dashboard                                                   |
| `Showcase.*.Primitives`    | The IDs of each of the three services, in a library of its own                                       | Domain primitives where a JSON context can see their converters                                                 |
| `Showcase.Archive`          | Azure Functions: keeps a record of each mission                                                      | Service Bus triggers, the outbox and inbox timers                                                               |
| `Showcase.MissionTool`      | A console tool with a service account: `status`, `plan`, `order-booster`, `order-payload`            | The console SDK, a `ServiceIdentity` caller                                                                     |
| `Showcase.AppHost`          | Aspire                                                                                               | Everything above, prepared and wired                                                                            |

## Contracts

Nothing that describes an API is kept by hand. The client libraries export the factory's `.proto` and the control room's GraphQL schema
from the built services. Each service declares the events it sends, and its build writes the AsyncAPI document of them into `asyncapi/`,
which is committed because the launch site and the control room receive each other's events. Whoever receives an event generates its type
from that document with an `EventContract` item (`build/EventContracts.targets`).

## Test

`test/Showcase.Tests` starts the AppHost with Aspire's testing host and flies one mission: ordered at the factory over gRPC, planned at
the launch site over HTTP, flown by the control room and watched over server-sent events. Each step waits for what the one before it
sent over Service Bus. Without Docker it is skipped, but not on CI, where it is one of the package tests of `build.yml`.
