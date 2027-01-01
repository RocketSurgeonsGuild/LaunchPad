# Events are declared on event hosts, and LaunchPad generates their delivery and their AsyncAPI document

An event is a type of its own that says something happened. An application declares the events it sends and receives on an event host, a partial class for one transport that lists them one by one, as an operation host lists its operations ([ADR-0003](0003-explicit-operation-hosts.md)). From that declaration LaunchPad generates the code that delivers the events and the AsyncAPI document that describes them. The document and the code that runs come from the same declaration, as the OpenAPI documents come from the endpoints LaunchPad generates, so the document can't list an event the application doesn't carry or miss one it does.

- **The transports in 2.0** are Azure Service Bus (send and receive), server-sent events and SignalR (send only). One publish goes to every event host that lists the event.
- **An event is a partial type marked `[Event]`**, with no reference to Keryx, so it can live in a contracts project that services share. LaunchPad writes its `IEvent`, which Foundation holds, and only an `IEvent` can be published; a received event needs neither, as it may be another team's type. A Keryx notification stays inside its process, and is never an event.
- **A received event has exactly one handler in the receiving service**, reached through Keryx so that its behaviors run. LaunchPad owns an abstract `Received<TEvent>` that is a Keryx request, and the application declares one sealed type derived from it beside the handler. The handler answers a fixed union whose cases say what becomes of the message: done, retry (with an optional delay) or reject (with a reason).

    ```csharp
    public static partial class OnPaymentSettled
    {
        public sealed record Message(PaymentSettled Event) : Received<PaymentSettled>(Event);

        private static ValueTask<Outcome> Handle(Message message) => ...;
    }
    ```

- **Stream operations stay in OpenAPI.** A stream is still one request with its answer, and OpenAPI 3.2 already describes it.

## Considered options

- **Describe the messaging code an application writes itself**, with a library that finds hubs and brokers. Rejected: LaunchPad had none to describe, and nothing found that way can be relied on to be complete.
- **Make a Keryx notification the event**, with the host deciding which ones leave the process. Rejected: an in-process notification could become part of a public contract by accident.
- **Declare on the operation host**, beside the operations of the same resource. Rejected: a broker has no HTTP host, and a worker that only handles events would need one.
- **Declare on the event type.** Rejected: it puts transport details in a shared contract, and the list of what an application sends would be spread across its types.
- **Handle one generic `Received<TEvent>` request directly**, so that the application writes only the handler. Keryx rejects a generic request and a handler outside its request's assembly, so this needs a change to Keryx. That change ([Keryx#63](https://github.com/RocketSurgeonsGuild/Keryx/pull/63)) came to about 800 added lines. It reversed one of Keryx's recorded decisions, brought back a check across assemblies that Keryx had dropped, and made LaunchPad 2.0 wait for a Keryx release. Rejected: that is too much to save one line for each event, and a generic base with sealed types derived from it is the pattern Keryx documents.
- **Have LaunchPad write the request of each received event before compilation.** LaunchPad's source generator can't write one Keryx sees. Rejected, with what the spikes found:
    - An MSBuild task that compiled the project's sources first worked, but cost about 430 ms per build on 1,000 files, couldn't see types other generators write, and left the editor showing an error for a new handler until the next build.
    - Roslyn's pre-compilation output kept the editor current, but its API is experimental and reads source as text, so it can bind the wrong type.

## Consequences

- Keryx needs no change and no release. The derived type is in the same assembly as its handler, as [ADR-0012](0012-keryx-is-the-mediator.md) asks of every request.
- The application writes one line for each event it receives. LaunchPad can offer it as a code fix.
- Keryx makes a derived type with no handler, or with two, a build error. It knows nothing of events, so LaunchPad reports an event the host lists that has no derived type, or more than one.
- `Received<TEvent>` implements a Keryx interface, so it is the first type of a LaunchPad package that depends on Keryx. It goes in the package for receiving, `Events.Consumers`, with all that only receives: the outcome union, what a transport hands a received event to, and what an inbox implements. An application that only sends events gets neither that package nor Keryx.
- LaunchPad's validator behavior answers the outcome union's reject case for an invalid received event, where an operation's response has an `UnprocessableEntity` case.
- The research behind this is in [`docs/design/asyncapi-research.md`](../design/asyncapi-research.md), and the design in [`docs/design/events.md`](../design/events.md).

## Amended

Amended 2026-12-23: the Keryx request of a received event is a sealed type the application derives from LaunchPad's `Received<TEvent>`. This ADR first chose a generic `Received<TEvent>` in Keryx itself, which is now the first of the rejected ways above to handle a received event. The rest of the decision stands.

Amended 2026-12-30: [ADR-0024](0024-event-packages-are-split-by-direction.md) says which packages the events come in. Keryx is a dependency of `Events.Consumers`, which this ADR first called a small package for `Received<TEvent>` alone. It has the rest of the receiving side too.
