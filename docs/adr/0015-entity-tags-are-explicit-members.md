# Entity tags are explicit members, and the handler compares them

Optimistic concurrency in LaunchPad is spelled out in the operation. A response marks one member `[ETag]` and a request marks one member `[IfMatch]`. The HTTP servers carry those two members in the `ETag` and `If-Match` headers, and the handler compares them and answers the `PreconditionFailed` case (412, gRPC `Aborted`, GraphQL `PRECONDITION_FAILED`) for a stale one. The generated servers compare nothing on a write, because only the handler holds the current state in the same transaction as the write, and a check made outside that transaction is a race.

An entity tag member is a `string`, a `byte[]` (sent as base 64) or any type that is both `ISpanParsable<T>` and `ISpanFormattable`, read and written with the invariant culture. A caller treats the value as opaque whatever its type.

What the servers do answer themselves is what needs no knowledge of the state:

- A request without `If-Match`, where the member is not nullable, is answered 428.
- An `If-Match` that does not parse as the member's type is answered 400. So is one that lists several entity tags where the member takes one.
- `If-Match: *` is read as no entity tag, so the handler skips its check.
- A GET whose response has an `[ETag]` member is answered 304, without its body, when `If-None-Match` equals the entity tag. The handler has already run by then, so this saves the transfer and nothing else.
- That same GET sends `Cache-Control: private, no-cache`, so a client keeps the response and asks again with `If-None-Match`.

## If-Match lists entity tags, and weak ones count

`If-Match` is a list: a caller may send every version it holds, and the write goes ahead when any of them is current. A request takes the whole list by declaring its `[IfMatch]` member as one, an array, a `List<T>` or an interface a list implements, of a type an entity tag can have (`byte[]` stays one entity tag). The handler gets every entity tag in that type and asks once: `request.IfMatch is { } tags && !tags.ContainsEntityTag(rocket.Version)`. `ContainsEntityTag` is in Foundation, and answers no for an empty or missing list, so a forgotten null check refuses the write instead of letting it through.

A header is taken whole or refused. One entity tag that does not parse or whose quote is not closed, `*` among others, or several where the member is a single value answer 400, because the handler would otherwise compare a part of what the caller sent and answer 412 to somebody who holds the current version. `[ETag]` stays one value, as a response has one.

Entity tags are compared weakly: `W/"7"` and `"7"` are the same one. RFC 9110 (section 13.1.1) asks for the strong comparison, in which a weak entity tag never matches. LaunchPad departs from it because a proxy that compresses an answer commonly weakens its `ETag`, and the caller can only send back what it got: with the strong comparison every write through such a proxy would answer 412. What the RFC protects is a caller that wants no write if anything about the representation changed, its bytes included. LaunchPad gives that up: the members here name a version of the state, which compression does not change. An application that sends a weak `[ETag]` of its own gets the same comparison for its writes.

A patch operation copies its `[IfMatch]` member to the `[IfMatch]` member of the request it patches, so one handler does the check for PUT and PATCH.

## Considered options

- **The server compares**, by sending the GET operation first. Rejected: the state can change between that read and the write, and every write would cost two handlers.
- **Read the entity tag from an EF Core concurrency token**, and turn `DbUpdateConcurrencyException` into `PreconditionFailed`. Rejected: Foundation and the generators know nothing of EF Core, and an operation's wire shape would then depend on its storage.
- **Strings only.** It was the first version. Dropped because a handler that keeps a counter or a row version converted it by hand in every operation.
- **A type of LaunchPad's own for If-Match** (`EntityTags<T>`, with a method that compares). Rejected: gRPC, GraphQL and the JSON of the request would each need to learn it, while all of them carry a list.
- **The server gives the handler the first entity tag**, as it did until now. Rejected: a caller whose list has the current version in second place got 412.
- **Every `[IfMatch]` member has to be a list.** Rejected: a caller that keeps one version is the usual one, and a single value says so in the contract.
- **An `[IfNoneMatch]` member and a `NotModified` case**, so a handler can skip loading. Rejected: gRPC and GraphQL have no 304 to answer it with, and the case would be an error that isn't one.

## Consequences

- gRPC and GraphQL carry both members as ordinary members. Nothing there reads a header.
- Protocol Buffers has no empty list: over gRPC a caller that sends one sends none, and the handler gets null. A handler that must not write without an entity tag asks without the null check, `!request.IfMatch.ContainsEntityTag(rocket.Version)`, which refuses both.
- A conditional GET costs as much on the server as an unconditional one.
- `[ApiError(412)]` with no gRPC status answers `Aborted`. `FailedPrecondition` stays the status of `Conflict`.
