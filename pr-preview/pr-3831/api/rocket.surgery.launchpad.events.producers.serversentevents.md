# Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents

- Package: `Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents`
- Version: `2.0.1-pr.1560`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3831-merge.Sha.b0a6fd66c8e9fdf4baec23597d62b9fcbbc18ae5/eventing/src/Events.Producers.ServerSentEvents)
- NuGet: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents

- [ServerSentEventsClients](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsclients.md) -- `class` `abstract` -- The clients connected to one event host over server-sent events. The code LaunchPad's analyzer writes for the host derives a class of its own from it, which is a singleton.
- [ServerSentEventsEventHost](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventseventhost.md) -- `class` `static` -- Registers the clients of an event host over server-sent events. The code LaunchPad's analyzer writes for the host calls it.
- [ServerSentEventsOptions](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsoptions.md) -- `class` `sealed` -- How the event hosts over server-sent events treat the clients connected to them.
- [ServerSentEventsPusher<TClients, TEvent>](/LaunchPad/pr-preview/pr-3831/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventspusher-2.md) -- `class` `sealed` -- Pushes one event to the clients of one event host. The code LaunchPad's analyzer writes for the host registers it.
