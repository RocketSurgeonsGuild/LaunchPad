# Idempotency is a member of the request and a mediator behavior

A request that must not run twice marks a string member `[IdempotencyKey]`. Over HTTP the member is read from the `Idempotency-Key` header, and over gRPC and GraphQL it is an ordinary member. A mediator behavior, compiled in Foundation (`IdempotencyBehavior`) and called by a template in every Keryx host, looks the key up in an `IIdempotencyStore`. A key it has seen is answered with the stored response and the handler does not run. The behavior sits in the mediator and not in the HTTP pipeline, so the three transports behave alike and what is replayed is the response the handler returned, whichever transport then writes it.

- **Scope.** A key belongs to one operation and one caller. `IIdempotencyScope` names the caller. The ASP.NET Core package registers one that uses the authenticated user's ID, and an application can replace it. With no caller the scope is the operation alone. With `Rocket.Surgery.LaunchPad.Authorization` ([ADR-0022](0022-a-request-states-who-may-send-it.md)) the caller is the one its check used: the token's issuer, the user's ID and the client ID, or the name of the service identity. A signed-in caller without an ID is an error there, since two of them would share a key.
- **Store.** `IIdempotencyStore` is in Foundation. The default, `HybridCacheIdempotencyStore`, keeps entries in HybridCache for 24 hours; a template registers it in a host that references `Microsoft.Extensions.Caching.Hybrid`. An application that needs the key written in the same transaction as its own data replaces the store.
- **What is stored.** Whatever the handler returned, error cases included, except a refusal: `Unauthorized`, `Forbidden`, any other case that answers 401 or 403, and a `Problem` that is one of them. The key is released, so a caller who signs in or is given the right can send the request again with it. (Until [#3582](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3582) refusals were stored too.) Authorization runs first, before a stored answer is looked up, so a caller who may no longer send the request gets none. Validation runs next, so a request that fails it stores nothing and can be corrected and sent again with the same key. A handler that throws stores nothing either.
- **Conflicts.** A key that arrives again with a different request is answered with the `UnprocessableEntity` case, and a key whose first request is still running with `Conflict`, as the IETF draft for the header says (422 and 409). The behavior answers both through the response's union cases ([ADR-0006](0006-union-responses-over-every-transport.md)), so a request with an `[IdempotencyKey]` member whose response has neither those cases nor `Problem` is an error at build time.

## Considered options

- **HTTP middleware that replays the raw response.** It needs no member and no union cases. Rejected: it covers one transport, and it stores bytes the application can't read or migrate.
- **Leave it to each handler**, with LaunchPad only binding the header. Rejected: every handler would repeat the lookup, the in-flight check and the comparison of requests, and those are the parts that are easy to get wrong.
- **Throw for the two conflicts.** Rejected: an operation that answers once reports a failure as a case of its response.

## Consequences

- With the default store an entry can be evicted or lost when the process restarts, and a retry after that runs the handler again. The default narrows the window for a double run and does not close it. A database store closes it.
- Requests are compared by a hash of their JSON, so a request with an `[IdempotencyKey]` member must be in a JSON context even where only gRPC carries it.
- `Idempotency-Key` is still an IETF draft. If its statuses change before it is published, LaunchPad's change with it.
