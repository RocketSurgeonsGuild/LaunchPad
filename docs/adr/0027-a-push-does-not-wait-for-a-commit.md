# A push to clients does not wait for a commit

Publishing and pushing are two calls. `IEventPublisher` keeps an event in the outbox of every event host over a broker that lists it, with the application's changes. `IEventPusher` gives an event to the clients connected to every event host over server-sent events or SignalR that lists it, at the moment it is called, whatever transaction is open. Neither does anything for the other.

Until now there was one call, and the publisher pushed once the changes were committed ([ADR-0020](0020-launchpad-carries-events-itself.md)). Entity Framework Core says too little about its transactions for that: LaunchPad had to follow savepoints, ambient and shared transactions, commits the database turned into rollbacks and commits whose answer was lost, and it pushed in the background from a queue with limits of its own. All of that served a message that may be lost anyway and that clients can't rely on.

## Consequences

- **The application decides when clients hear of something**, and can read it in the code: after the save.
- **A push can be about something that did not happen**, when it is called before a save that fails or in a transaction that is rolled back.
- **In a handler of a received event** the inbox commits after the handler, so a push is always ahead of the commit, and happens again when the event is delivered again.
- **A push fails to its caller**, who waits for SignalR's backplane if there is one. There is no queue, no limit of its own and no background work.
- **An event for a broker and for clients is published and pushed**, and has another ID at each. Nothing tells a client that got one and a service that got the other that they are the same, unless the event says so itself.
- **The inbox keeps its own guard.** It still refuses a handler that commits, rolls back or leaves its transaction, and still finds out whether its own commit kept anything.

## Considered options

- **Keep one call, and push without waiting.** Rejected: `PublishAsync` comes before the save for the outbox, so every push would be ahead of its changes.
- **Keep waiting for the commit in the simple cases only.** Rejected: telling those cases from the others is what most of the code was for.
