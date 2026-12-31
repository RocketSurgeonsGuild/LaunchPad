# Rocket.Surgery.LaunchPad.Events.Consumers

- Package: `Rocket.Surgery.LaunchPad.Events.Consumers`
- Version: `2.0.1-beta.694`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.main.Sha.42ef202c3c697eab7ef768320a2c2d98b1fb6e1f/eventing/src/Events.Consumers)
- NuGet: [Rocket.Surgery.LaunchPad.Events.Consumers](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.Consumers)

## Namespaces

### Rocket.Surgery.LaunchPad.Events

- [Done](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/done.md) -- `record` `sealed` -- The event is handled, and the message is taken off the subscription.
- [EventReceiver](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/eventreceiver.md) -- `class` `static` -- Makes what hands a received event to its handler. The code LaunchPad's analyzer writes for an event host calls it for each event the host receives.
- [IEventInbox<TRequest, TResponse>](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/ieventinbox-2.md) -- `interface` -- Handles each event an event host receives once, however often it is delivered: it records the event together with the changes of its handler, and skips one it has recorded already. A package for a database implements it, and the behavior LaunchPad writes into a Keryx host asks for it once the event is valid.
- [IEventReceiver](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/ieventreceiver.md) -- `interface` -- Hands each delivery of one event to its handler. A broker's transport calls it and settles the message as the outcome says. The one an event host gives it sends the event through Keryx.
- [IInboxStore](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/iinboxstore.md) -- `interface` -- Where an inbox is kept, as the one that cleans it sees it. A package for a database implements it, and registers it with [InboxRegistrationExtensions.TryAddInbox(IServiceCollection, string, Func<IServiceProvider, IInboxStore>)](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/inboxregistrationextensions/methods.md#tryaddinbox-iservicecollection-string-func-iserviceprovider-iinboxstore).
- [InboxRegistrationExtensions](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/inboxregistrationextensions.md) -- `class` `static` -- Registers an inbox and what cleans it. A package that keeps inboxes in a database calls it; an application calls that package.
- [IncomingEvent](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/incomingevent.md) -- `record` `sealed` -- One delivery of an event by a broker: its JSON, and what the message says about its publish.
- [IReceivedEvent](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/ireceivedevent.md) -- `interface` -- What every `Events.Received`1` knows about its message, whatever the event. A Keryx behavior that is only for received events constrains its request to it.
- [Outcome](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/outcome.md) -- `struct` `readonly` -- What the handler of a received event answers, which says what becomes of the message: [Done](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/done.md), [Retry](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/retry.md) or [Reject](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/reject.md). A handler that throws means [Retry](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/retry.md).
- [Received<TEvent>](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/received-1.md) -- `record` `abstract` -- The Keryx request of an event the application receives. An application derives one sealed type from it for each event its event hosts list with `[Receives<TEvent>]`, beside the event's one handler, which answers an [Outcome](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/outcome.md).
- [ReceivedEventRejection](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/receivedeventrejection.md) -- `class` `sealed` -- Makes the [Reject](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/reject.md) of a received event that doesn't meet its rules, where an operation's response has an `Foundation.UnprocessableEntity` case. The validation behavior resolves it; the code LaunchPad's analyzer writes registers it.
- [ReceivedEventServiceCollectionExtensions](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/receivedeventservicecollectionextensions.md) -- `class` `static` -- Registers what validates the events an application receives.
- [ReceivingInstrumentation](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/receivinginstrumentation.md) -- `class` `static` -- The span of each delivery of an event to an application that handles it. It belongs to the activity source of `Events.EventsInstrumentation`.
- [Reject](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/reject.md) -- `record` `sealed` -- The event can never be handled. The message goes to the dead-letter queue at once.
- [RejectReasons](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/rejectreasons.md) -- `class` `static` -- The reasons LaunchPad itself rejects a received event for, before its handler sees it.
- [Retry](/LaunchPad/api/rocket.surgery.launchpad.events.consumers/retry.md) -- `record` `sealed` -- The event could not be handled now, and is delivered again later. The broker counts the deliveries, and moves the message to its dead-letter queue after the last one it allows.
