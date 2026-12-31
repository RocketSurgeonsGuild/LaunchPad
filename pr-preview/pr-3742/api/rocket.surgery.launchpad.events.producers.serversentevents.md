# Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents

- Package: `Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents`
- Version: `2.0.1-pr.1696`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3742-merge.Sha.e5783604320422aeda43c28a134365191ac04a5b/eventing/src/Events.Producers.ServerSentEvents)
- NuGet: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents

- [ServerSentEventsClients](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsclients.md) -- `class` `abstract` -- The clients connected to one event host over server-sent events. The code LaunchPad's analyzer writes for the host derives a class of its own from it, which is a singleton.
- [ServerSentEventsOptions](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventsoptions.md) -- `class` `sealed` -- How the event hosts over server-sent events treat the clients connected to them.
- [ServerSentEventsPusher<TClients, TEvent>](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventspusher-2.md) -- `class` `sealed` -- Pushes one event to the clients of one event host. The code LaunchPad's analyzer writes for the host registers it.
