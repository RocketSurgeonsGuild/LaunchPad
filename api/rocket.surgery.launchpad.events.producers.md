# Rocket.Surgery.LaunchPad.Events.Producers

- Package: `Rocket.Surgery.LaunchPad.Events.Producers`
- Version: `2.0.1-beta.694`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.main.Sha.42ef202c3c697eab7ef768320a2c2d98b1fb6e1f/eventing/src/Events.Producers)
- NuGet: [Rocket.Surgery.LaunchPad.Events.Producers](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.Producers)

## Namespaces

### Rocket.Surgery.LaunchPad.Events

- [EventCommit](/LaunchPad/api/rocket.surgery.launchpad.events.producers/eventcommit.md) -- `class` `sealed` -- What waits for the changes one event was published with: the hosts that push the event to connected clients, which can't take a push back. Whoever saves those changes says when they are committed, with [EventCommit.CommittedAsync](/LaunchPad/api/rocket.surgery.launchpad.events.producers/eventcommit/methods.md#committedasync). When they are rolled back or never saved it says nothing, and nothing is pushed.
- [EventPublisherServiceCollectionExtensions](/LaunchPad/api/rocket.surgery.launchpad.events.producers/eventpublisherservicecollectionextensions.md) -- `class` `static` -- Registers what an application publishes events with.
- [EventRefusedException](/LaunchPad/api/rocket.surgery.launchpad.events.producers/eventrefusedexception.md) -- `class` `sealed` -- An event that can never be sent as it is, for example because it is larger than the broker allows. An [IEventSender](/LaunchPad/api/rocket.surgery.launchpad.events.producers/ieventsender.md) throws it, and an outbox then sets the event aside instead of sending it again.
- [IEventOutbox<TEvent>](/LaunchPad/api/rocket.surgery.launchpad.events.producers/ieventoutbox-1.md) -- `interface` -- Keeps a published event together with the application's own changes, to be sent once they are committed. LaunchPad's analyzer registers one for each event an event host over a broker lists; an application publishes with [IEventPublisher](/LaunchPad/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md) instead.
- [IEventPublisher](/LaunchPad/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md) -- `interface` -- Publishes events: plain types that say something happened. One publish sends the event over every event host that lists it with `[Sends<T>]`.
- [IEventPusher<TEvent>](/LaunchPad/api/rocket.surgery.launchpad.events.producers/ieventpusher-1.md) -- `interface` -- Pushes an event to the clients that are connected to one event host. LaunchPad's analyzer registers one for each event an event host over a client transport lists; an application publishes with [IEventPublisher](/LaunchPad/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md) instead.
- [IEventSender](/LaunchPad/api/rocket.surgery.launchpad.events.producers/ieventsender.md) -- `interface` -- Sends one event of one event host to a broker. A transport implements it, and an outbox calls it for the events that are committed.
- [IEventTransaction](/LaunchPad/api/rocket.surgery.launchpad.events.producers/ieventtransaction.md) -- `interface` -- Knows whether the scope an event is published in has a transaction open, so that an event no outbox keeps, because only hosts over a client transport list it, still waits for the commit. A package for a database can register one, as a scoped service.
- [IOutboxSender](/LaunchPad/api/rocket.surgery.launchpad.events.producers/ioutboxsender.md) -- `interface` -- Sends the committed events of one outbox to their brokers, wherever the outbox is kept. An application has one for each of its outboxes: ask for an `Generic.IEnumerable`1` of it.
- [IOutboxStore](/LaunchPad/api/rocket.surgery.launchpad.events.producers/ioutboxstore.md) -- `interface` -- Where an outbox is kept, as the one that sends it sees it: the committed messages, and the lease that says which instance of the application sends them. A package for a database implements it, and registers it with [OutboxRegistrationExtensions.TryAddOutbox(IServiceCollection, string, Func<IServiceProvider, IOutboxStore>)](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxregistrationextensions/methods.md#tryaddoutbox-iservicecollection-string-func-iserviceprovider-ioutboxstore).
- [OutboxMessage](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxmessage.md) -- `class` -- An event in an outbox: it is saved with the application's changes, and deleted once the event is sent.
- [OutboxOptions](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxoptions.md) -- `class` `sealed` -- How the outboxes of an application are sent.
- [OutboxRegistrationExtensions](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxregistrationextensions.md) -- `class` `static` -- Registers an outbox and what sends it. A package that keeps outboxes in a database calls it; an application calls that package.
- [OutboxRoute](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxroute.md) -- `struct` `readonly` -- Which event of which event host a message is.
- [OutgoingEvent](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outgoingevent.md) -- `record` `sealed` -- A published event on its way to a broker: its JSON, and what the outbox kept of its publish.
- [PublishedEvent<TEvent>](/LaunchPad/api/rocket.surgery.launchpad.events.producers/publishedevent-1.md) -- `record` `sealed` -- One publish of an event, as every transport gets it.
- [SendingInstrumentation](/LaunchPad/api/rocket.surgery.launchpad.events.producers/sendinginstrumentation.md) -- `class` `static` -- The spans of publishing an event and of each event host that sends it. They belong to the activity source of `Events.EventsInstrumentation`.

### Rocket.Surgery.LaunchPad.Events.Joints

- [EventsJoint](/LaunchPad/api/rocket.surgery.launchpad.events.producers/eventsjoint.md) -- `class` `sealed` -- A joint that registers the [IEventPublisher](/LaunchPad/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md), so any code can publish an event whether or not an event host lists it. Implements the `Joints.IServiceJoint`
