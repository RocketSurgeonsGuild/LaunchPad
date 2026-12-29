# Rocket.Surgery.LaunchPad.Foundation.Events.Receiving

- Package: `Rocket.Surgery.LaunchPad.Foundation.Events.Receiving`
- Version: `2.0.1-pr.1478`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3597-merge.Sha.1c6eabbafdb77a6aa652d5894e68fda736509b57/src/Foundation.Events.Receiving)
- NuGet: [Rocket.Surgery.LaunchPad.Foundation.Events.Receiving](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Foundation.Events.Receiving)

## Namespaces

### Rocket.Surgery.LaunchPad.Events

- [EventReceiver](/LaunchPad/pr-preview/pr-3597/api/rocket.surgery.launchpad.foundation.events.receiving/eventreceiver.md) -- `class` `static` -- Makes what hands a received event to its handler. The code LaunchPad's analyzer writes for an event host calls it for each event the host receives.
- [IReceivedEvent](/LaunchPad/pr-preview/pr-3597/api/rocket.surgery.launchpad.foundation.events.receiving/ireceivedevent.md) -- `interface` -- What every `Events.Received`1` knows about its message, whatever the event. A Keryx behavior that is only for received events constrains its request to it.
- [Received<TEvent>](/LaunchPad/pr-preview/pr-3597/api/rocket.surgery.launchpad.foundation.events.receiving/received-1.md) -- `record` `abstract` -- The Keryx request of an event the application receives. An application derives one sealed type from it for each event its event hosts list with `[Receives<TEvent>]`, beside the event's one handler, which answers an `Events.Outcome`.
- [ReceivedEventServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3597/api/rocket.surgery.launchpad.foundation.events.receiving/receivedeventservicecollectionextensions.md) -- `class` `static` -- Registers what validates the events an application receives.
