# Rocket.Surgery.LaunchPad.Events.Producers.SignalR

- Package: `Rocket.Surgery.LaunchPad.Events.Producers.SignalR`
- Version: `2.0.1-pr.1597`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/eventing/src/Events.Producers.SignalR)
- NuGet: [Rocket.Surgery.LaunchPad.Events.Producers.SignalR](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.Producers.SignalR)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.Producers.SignalR

- [SignalREventHost](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.signalr/signalreventhost.md) -- `class` `static` -- Registers and maps the hub of an event host over SignalR. The code LaunchPad's analyzer writes for the host calls it.
- [SignalREventsOptions](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.signalr/signalreventsoptions.md) -- `class` `sealed` -- How the event hosts over SignalR treat the clients connected to them. An application's own hubs are left alone.
- [SignalRPusher<THub>](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.signalr/signalrpusher-1.md) -- `class` `sealed` -- Pushes the events of one event host to its clients, by calling the client's method named after the event with the event and its CloudEvents attributes. The code LaunchPad's analyzer writes for the host registers it.
