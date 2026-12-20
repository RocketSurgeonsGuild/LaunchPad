# Events are declared on event hosts, and LaunchPad generates their delivery and their AsyncAPI document

An event is a type of its own that says something happened. An application declares the events it sends and receives on an event host, a partial class for one transport that lists them one by one, as an operation host lists its operations ([ADR-0003](0003-explicit-operation-hosts.md)). From that declaration LaunchPad generates the code that delivers the events and the AsyncAPI document that describes them. The document and the code that runs come from the same declaration, as the OpenAPI documents come from the endpoints LaunchPad generates, so the document can't list an event the application doesn't carry or miss one it does.

- **The transports in 2.0** are Azure Service Bus (send and receive), server-sent events and SignalR (send only). One publish goes to every event host that lists the event.
- **An event is a plain type**, with no reference to Keryx, so it can live in a contracts project that services share. A Keryx notification stays inside its process, and is never an event.
- **A received event has exactly one handler in the receiving service**, reached through Keryx so that its behaviors run. Keryx gains a generic `Received<TEvent>` request for this, and the handler answers a fixed union whose cases say what becomes of the message: done, retry (with an optional delay) or reject (with a reason).
- **Stream operations stay in OpenAPI.** A stream is still one request with its answer, and OpenAPI 3.2 already describes it.

## Considered options

- **Describe the messaging code an application writes itself**, with a library that finds hubs and brokers. Rejected: LaunchPad had none to describe, and nothing found that way can be relied on to be complete.
- **Make a Keryx notification the event**, with the host deciding which ones leave the process. Rejected: an in-process notification could become part of a public contract by accident.
- **Declare on the operation host**, beside the operations of the same resource. Rejected: a broker has no HTTP host, and a worker that only handles events would need one.
- **Declare on the event type.** Rejected: it puts transport details in a shared contract, and the list of what an application sends would be spread across its types.
- **Have the application write the Keryx request of each received event**, or have LaunchPad write it before compilation. Keryx requires a request to be handled in the assembly that declares it, and LaunchPad's source generator can't write one Keryx sees. Rejected, with what the spikes found:
    - An MSBuild task that compiled the project's sources first worked, but cost about 430 ms per build on 1,000 files, couldn't see types other generators write, and left the editor showing an error for a new handler until the next build.
    - Roslyn's pre-compilation output kept the editor current, but its API is experimental and reads source as text, so it can bind the wrong type.
    - A code fix that writes the request once is robust, but leaves the request in the application, which was what this tried to avoid.

    The generic request in Keryx was chosen instead, although it reverses one of Keryx's recorded decisions and brings back a check across assemblies that Keryx had dropped.

## Consequences

- LaunchPad 2.0 needs a Keryx release with `Received<TEvent>` first.
- Keryx checks the handler of each request, not of each event, so LaunchPad reports an event with no handler, or with two.
- A handler of `Received<TEvent>` is the one exception to [ADR-0012](0012-keryx-is-the-mediator.md)'s rule that a handler is in the same assembly as its request.
- LaunchPad's validator behavior answers the outcome union's reject case for an invalid received event, where an operation's response has an `UnprocessableEntity` case.
- The research behind this is in [`docs/design/asyncapi-research.md`](../design/asyncapi-research.md), and the design in [`docs/design/events.md`](../design/events.md).
