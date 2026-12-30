# Rocket.Surgery.LaunchPad.ServerSentEvents

- Package: `Rocket.Surgery.LaunchPad.ServerSentEvents`
- Version: `2.0.1-pr.1506`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3696-merge.Sha.84b3e87d4a8047ecfd7adc11478cd073fea2dc1e/src/ServerSentEvents)
- NuGet: [Rocket.Surgery.LaunchPad.ServerSentEvents](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.ServerSentEvents)

## Namespaces

### Rocket.Surgery.LaunchPad.AspNetCore.ServerSentEvents

- [ServerSentEventsClients](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.serversentevents/serversenteventsclients.md) -- `class` `abstract` -- The clients connected to one event host over server-sent events. The code LaunchPad's analyzer writes for the host derives a class of its own from it, which is a singleton.
- [ServerSentEventsOptions](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.serversentevents/serversenteventsoptions.md) -- `class` `sealed` -- How the event hosts over server-sent events treat the clients connected to them.
- [ServerSentEventsPusher<TClients, TEvent>](/LaunchPad/pr-preview/pr-3696/api/rocket.surgery.launchpad.serversentevents/serversenteventspusher-2.md) -- `class` `sealed` -- Pushes one event to the clients of one event host. The code LaunchPad's analyzer writes for the host registers it.
