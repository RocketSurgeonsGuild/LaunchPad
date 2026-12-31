# Rocket.Surgery.LaunchPad.ServerSentEvents

- Package: `Rocket.Surgery.LaunchPad.ServerSentEvents`
- Version: `2.0.1-pr.1697`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3747-merge.Sha.4f280792f64bbc6e9004be5d37f1a901533d8404/eventing/src/ServerSentEvents)
- NuGet: [Rocket.Surgery.LaunchPad.ServerSentEvents](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.ServerSentEvents)

## Namespaces

### Rocket.Surgery.LaunchPad.AspNetCore.ServerSentEvents

- [ServerSentEventsClients](/LaunchPad/pr-preview/pr-3747/api/rocket.surgery.launchpad.serversentevents/serversenteventsclients.md) -- `class` `abstract` -- The clients connected to one event host over server-sent events. The code LaunchPad's analyzer writes for the host derives a class of its own from it, which is a singleton.
- [ServerSentEventsOptions](/LaunchPad/pr-preview/pr-3747/api/rocket.surgery.launchpad.serversentevents/serversenteventsoptions.md) -- `class` `sealed` -- How the event hosts over server-sent events treat the clients connected to them.
- [ServerSentEventsPusher<TClients, TEvent>](/LaunchPad/pr-preview/pr-3747/api/rocket.surgery.launchpad.serversentevents/serversenteventspusher-2.md) -- `class` `sealed` -- Pushes one event to the clients of one event host. The code LaunchPad's analyzer writes for the host registers it.
