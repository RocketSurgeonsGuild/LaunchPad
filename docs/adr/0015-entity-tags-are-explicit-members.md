# Entity tags are explicit members, and the handler compares them

Optimistic concurrency in LaunchPad is spelled out in the operation. A response marks one member `[ETag]` and a request marks one member `[IfMatch]`. The HTTP servers carry those two members in the `ETag` and `If-Match` headers, and the handler compares them and answers the `PreconditionFailed` case (412, gRPC `Aborted`, GraphQL `PRECONDITION_FAILED`) for a stale one. The generated servers compare nothing on a write, because only the handler holds the current state in the same transaction as the write, and a check made outside that transaction is a race.

An entity tag member is a `string`, a `byte[]` (sent as base 64) or any type that is both `ISpanParsable<T>` and `ISpanFormattable`, read and written with the invariant culture. A caller treats the value as opaque whatever its type.

What the servers do answer themselves is what needs no knowledge of the state:

- A request without `If-Match`, where the member is not nullable, is answered 428.
- An `If-Match` that does not parse as the member's type is answered 400.
- `If-Match: *` is read as no entity tag, so the handler skips its check.
- A GET whose response has an `[ETag]` member is answered 304, without its body, when `If-None-Match` equals the entity tag. The handler has already run by then, so this saves the transfer and nothing else.
- That same GET sends `Cache-Control: private, no-cache`, so a client keeps the response and asks again with `If-None-Match`.

A patch operation copies its `[IfMatch]` member to the `[IfMatch]` member of the request it patches, so one handler does the check for PUT and PATCH.

## Considered options

- **The server compares**, by sending the GET operation first. Rejected: the state can change between that read and the write, and every write would cost two handlers.
- **Read the entity tag from an EF Core concurrency token**, and turn `DbUpdateConcurrencyException` into `PreconditionFailed`. Rejected: Foundation and the generators know nothing of EF Core, and an operation's wire shape would then depend on its storage.
- **Strings only.** It was the first version. Dropped because a handler that keeps a counter or a row version converted it by hand in every operation.
- **An `[IfNoneMatch]` member and a `NotModified` case**, so a handler can skip loading. Rejected: gRPC and GraphQL have no 304 to answer it with, and the case would be an error that isn't one.

## Consequences

- gRPC and GraphQL carry both members as ordinary members. Nothing there reads a header.
- A conditional GET costs as much on the server as an unconditional one.
- `[ApiError(412)]` with no gRPC status answers `Aborted`. `FailedPrecondition` stays the status of `Conflict`.
