# Rocket.Surgery.LaunchPad.ServerSentEvents

- Package: `Rocket.Surgery.LaunchPad.ServerSentEvents`
- Version: `2.0.1-pr.1447`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3553-merge.Sha.728c74ae767d9d9adea153ff5a89810b3d7b0e90/src/ServerSentEvents)
- NuGet: [Rocket.Surgery.LaunchPad.ServerSentEvents](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.ServerSentEvents)

## Namespaces

### Rocket.Surgery.LaunchPad.AspNetCore.ServerSentEvents

- [ServerSentEventsClients](/LaunchPad/pr-preview/pr-3553/api/rocket.surgery.launchpad.serversentevents/serversenteventsclients.md) -- `class` `abstract` -- The clients connected to one event host over server-sent events. The code LaunchPad's analyzer writes for the host derives a class of its own from it, which is a singleton.
- [ServerSentEventsOptions](/LaunchPad/pr-preview/pr-3553/api/rocket.surgery.launchpad.serversentevents/serversenteventsoptions.md) -- `class` `sealed` -- How the event hosts over server-sent events treat the clients connected to them.
- [ServerSentEventsPusher<TClients, TEvent>](/LaunchPad/pr-preview/pr-3553/api/rocket.surgery.launchpad.serversentevents/serversenteventspusher-2.md) -- `class` `sealed` -- Pushes one event to the clients of one event host. The code LaunchPad's analyzer writes for the host registers it.
