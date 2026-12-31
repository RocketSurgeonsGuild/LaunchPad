# Rocket.Surgery.LaunchPad.Events.Producers.SignalR

- Package: `Rocket.Surgery.LaunchPad.Events.Producers.SignalR`
- Version: `2.0.1-beta.742`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.main.Sha.d981eb1c0cbf9a74142b3328ebe5ab4d3207cf14/eventing/src/Events.Producers.SignalR)
- NuGet: [Rocket.Surgery.LaunchPad.Events.Producers.SignalR](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.Producers.SignalR)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.Producers.SignalR

- [SignalREventHost](/LaunchPad/api/rocket.surgery.launchpad.events.producers.signalr/signalreventhost.md) -- `class` `static` -- Registers and maps the hub of an event host over SignalR. The code LaunchPad's analyzer writes for the host calls it.
- [SignalREventsOptions](/LaunchPad/api/rocket.surgery.launchpad.events.producers.signalr/signalreventsoptions.md) -- `class` `sealed` -- How the event hosts over SignalR treat the clients connected to them. An application's own hubs are left alone.
- [SignalRPusher<THub, TEvent>](/LaunchPad/api/rocket.surgery.launchpad.events.producers.signalr/signalrpusher-2.md) -- `class` `sealed` -- Pushes one event to the clients of one event host, by calling the client's method named after it with the event and its CloudEvents attributes. The code LaunchPad's analyzer writes for the host registers it.
