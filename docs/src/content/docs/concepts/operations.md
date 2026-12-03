---
title: Operations and operation hosts
description: An operation is a Keryx request exposed over a transport. Operation hosts list the operations a server exposes.
---

An **operation** is a mediator request, together with its response, that is exposed over one or more transports. `GetRocket.Request` is
the same operation whether it is reached as `GET /api/rockets/{id}`, as a gRPC method or as a GraphQL field. On the server, each one
reaches its handler through the mediator, [Keryx](https://github.com/RocketSurgeonsGuild/Keryx): `sender.Send(new GetRocket.Request(id))`.

LaunchPad's API generators write the endpoints, services and resolvers that carry operations. Clients are generated from what those servers
describe: their OpenAPI document, GraphQL schema or `.proto`. The [API generators guide](../../guides/api-generators/) shows how to use
them; this page explains the vocabulary.

## The pieces

| Term                  | Meaning                                                                                                                             |
| --------------------- | ----------------------------------------------------------------------------------------------------------------------------------- |
| **Operation**         | A mediator request and its response, exposed over a transport. Its name comes from the request: `GetRocket.Request` is `GetRocket`. |
| **Contracts project** | The project holding the requests and responses, shared by the servers that expose them.                                             |
| **Transport**         | A way of carrying an operation: Minimal API, MVC controllers, gRPC or GraphQL.                                                      |
| **Operation host**    | A server type that lists, one by one, the operations it exposes over one transport.                                                 |
| **Group**             | The name a host gives its operations: the middle of their routes, the gRPC package and service.                                     |
| **Mediator**          | The library that dispatches an operation's request to its handler. LaunchPad's is Keryx.                                            |

## Operation hosts

An operation is reachable only where a host lists it with `[Operation<TRequest>]`:

```csharp
// A Minimal API host in the web project.
[Operation<GetRocket.Request>]
[Operation<CreateRocket.Request>]
public static partial class RocketsEndpoints;
```

Referencing a contracts project exposes nothing by itself, and each server shows exactly which operations it exposes. LaunchPad chose this
over scanning the contracts for marked requests, which would make every marked request public on every server that references them
([ADR-0003](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0003-explicit-operation-hosts.md)).

The host's **transport** is inferred from its base type, a transport attribute or its name: `…Endpoints` is Minimal API, `…Controller` is
MVC, `…Service` is gRPC and `…Mutations` is GraphQL. The generator writes a complete member for each listed operation and adds whatever
else the transport needs on the host.

The host also owns the **group**, by default its name without the suffix in kebab-case: `RocketsEndpoints` and `RocketsService` are both
`rockets`, so the operations live under `/api/rockets` and in the gRPC service `rockets.Rockets`.

## Clients

The generators don't write clients. A server describes its operations in the transport's standard format, and a client generator for that
format (Kiota or Refitter for OpenAPI, which [Chirograph](https://rocketsurgeonsguild.github.io/Chirograph/) runs at build, StrawberryShake
for GraphQL, Grpc.Tools for a `.proto`) writes the client. A client then needs neither
the contracts project nor a mediator, and a route or name the server changes reaches it with the next generated client.

## The mediator

The **mediator** is the library that dispatches a request to its handler. LaunchPad's API generators, packages and samples use one,
[Keryx](https://github.com/RocketSurgeonsGuild/Keryx), and the generators write code against it directly: a request implements Keryx's
`IRequest<TResponse>`, `IRequest` or `IStreamRequest<TItem>`, and a generated server sends it through Keryx's `ISender`. LaunchPad no longer
has mediator profiles, the descriptions that let the generators work with several mediator libraries
([ADR-0012](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0012-keryx-is-the-mediator.md)). The
[API generators guide](../../guides/api-generators/#the-mediator) shows how requests and handlers are written.

## Validation

A request marked with ZeroAlloc.Validation's `[Validate]` is checked before its handler runs. A request that fails is answered with the
`UnprocessableEntity` case of its union response, so every transport reports a validation failure the way it reports any other error
case. See [validation](../../guides/api-generators/#validation) in the guide.

The terms on this page are defined in the repository's
[glossary](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/GLOSSARY.md).
