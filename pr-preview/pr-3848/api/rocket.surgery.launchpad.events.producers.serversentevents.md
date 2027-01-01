# Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents

- Package: `Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents`
- Version: `2.0.1-pr.1598`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events.Producers.ServerSentEvents)
- NuGet: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents

- [ServerSentEventsClients](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsclients.md) -- `class` `abstract` -- The clients connected to one event host over server-sent events. The code LaunchPad's analyzer writes for the host derives a class of its own from it, which is a singleton.
- [ServerSentEventsEventHost](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventseventhost.md) -- `class` `static` -- Registers the clients of an event host over server-sent events. The code LaunchPad's analyzer writes for the host calls it.
- [ServerSentEventsOptions](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsoptions.md) -- `class` `sealed` -- How the event hosts over server-sent events treat the clients connected to them.
- [ServerSentEventsPusher<TClients>](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventspusher-1.md) -- `class` `sealed` -- Pushes the events of one event host to its clients. The code LaunchPad's analyzer writes for the host registers it.
