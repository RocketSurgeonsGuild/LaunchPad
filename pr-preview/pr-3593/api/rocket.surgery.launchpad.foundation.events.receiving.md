# Rocket.Surgery.LaunchPad.Foundation.Events.Receiving

- Package: `Rocket.Surgery.LaunchPad.Foundation.Events.Receiving`
- Version: `2.0.1-pr.1473`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3593-merge.Sha.389bfd6749ab42da7beeed942d985478900b4dd6/src/Foundation.Events.Receiving)
- NuGet: [Rocket.Surgery.LaunchPad.Foundation.Events.Receiving](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Foundation.Events.Receiving)

## Namespaces

### Rocket.Surgery.LaunchPad.Events

- [EventReceiver](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation.events.receiving/eventreceiver.md) -- `class` `static` -- Makes what hands a received event to its handler. The code LaunchPad's analyzer writes for an event host calls it for each event the host receives.
- [IReceivedEvent](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation.events.receiving/ireceivedevent.md) -- `interface` -- What every `Events.Received`1` knows about its message, whatever the event. A Keryx behavior that is only for received events constrains its request to it.
- [Received<TEvent>](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation.events.receiving/received-1.md) -- `record` `abstract` -- The Keryx request of an event the application receives. An application derives one sealed type from it for each event its event hosts list with `[Receives<TEvent>]`, beside the event's one handler, which answers an `Events.Outcome`.
- [ReceivedEventServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation.events.receiving/receivedeventservicecollectionextensions.md) -- `class` `static` -- Registers what validates the events an application receives.
