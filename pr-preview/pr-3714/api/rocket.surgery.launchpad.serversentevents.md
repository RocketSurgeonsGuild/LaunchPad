# Rocket.Surgery.LaunchPad.ServerSentEvents

- Package: `Rocket.Surgery.LaunchPad.ServerSentEvents`
- Version: `2.0.1-pr.1655`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3714-merge.Sha.3082c7062c1bd79b5c4ccd6ef5d5cfc49a5e190d/eventing/src/ServerSentEvents)
- NuGet: [Rocket.Surgery.LaunchPad.ServerSentEvents](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.ServerSentEvents)

## Namespaces

### Rocket.Surgery.LaunchPad.AspNetCore.ServerSentEvents

- [ServerSentEventsClients](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.serversentevents/serversenteventsclients.md) -- `class` `abstract` -- The clients connected to one event host over server-sent events. The code LaunchPad's analyzer writes for the host derives a class of its own from it, which is a singleton.
- [ServerSentEventsOptions](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.serversentevents/serversenteventsoptions.md) -- `class` `sealed` -- How the event hosts over server-sent events treat the clients connected to them.
- [ServerSentEventsPusher<TClients, TEvent>](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.serversentevents/serversenteventspusher-2.md) -- `class` `sealed` -- Pushes one event to the clients of one event host. The code LaunchPad's analyzer writes for the host registers it.
