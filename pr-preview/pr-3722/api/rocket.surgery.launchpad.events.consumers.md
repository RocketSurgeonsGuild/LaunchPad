# Rocket.Surgery.LaunchPad.Events.Consumers

- Package: `Rocket.Surgery.LaunchPad.Events.Consumers`
- Version: `2.0.1-pr.1736`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3722-merge.Sha.75d1ee9e8e97b52207ce8b1e8b5dadd0bb2e1d31/eventing/src/Events.Consumers)
- NuGet: [Rocket.Surgery.LaunchPad.Events.Consumers](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.Consumers)

## Namespaces

### Rocket.Surgery.LaunchPad.Events

- [EventReceiver](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.consumers/eventreceiver.md) -- `class` `static` -- Makes what hands a received event to its handler. The code LaunchPad's analyzer writes for an event host calls it for each event the host receives.
- [IReceivedEvent](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.consumers/ireceivedevent.md) -- `interface` -- What every `Events.Received`1` knows about its message, whatever the event. A Keryx behavior that is only for received events constrains its request to it.
- [Received<TEvent>](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.consumers/received-1.md) -- `record` `abstract` -- The Keryx request of an event the application receives. An application derives one sealed type from it for each event its event hosts list with `[Receives<TEvent>]`, beside the event's one handler, which answers an `Events.Outcome`.
- [ReceivedEventServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3722/api/rocket.surgery.launchpad.events.consumers/receivedeventservicecollectionextensions.md) -- `class` `static` -- Registers what validates the events an application receives.
