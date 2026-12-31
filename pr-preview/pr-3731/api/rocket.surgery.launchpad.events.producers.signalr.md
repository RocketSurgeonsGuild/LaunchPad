# Rocket.Surgery.LaunchPad.Events.Producers.SignalR

- Package: `Rocket.Surgery.LaunchPad.Events.Producers.SignalR`
- Version: `2.0.1-pr.1769`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3731-merge.Sha.bc57f6394bed56f2b26d79a03565b3d03ef24997/eventing/src/Events.Producers.SignalR)
- NuGet: [Rocket.Surgery.LaunchPad.Events.Producers.SignalR](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.Producers.SignalR)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.Producers.SignalR

- [SignalREventHost](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events.producers.signalr/signalreventhost.md) -- `class` `static` -- Registers and maps the hub of an event host over SignalR. The code LaunchPad's analyzer writes for the host calls it.
- [SignalRPusher<THub, TEvent>](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events.producers.signalr/signalrpusher-2.md) -- `class` `sealed` -- Pushes one event to the clients of one event host, by calling the client's method named after it with the event and its CloudEvents attributes. The code LaunchPad's analyzer writes for the host registers it.
