# Rocket.Surgery.LaunchPad.SignalR

- Package: `Rocket.Surgery.LaunchPad.SignalR`
- Version: `2.0.1-pr.1758`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3788-merge.Sha.bb95dfb7574d2b42e8677f48dcaaa255b821be25/eventing/src/SignalR)
- NuGet: [Rocket.Surgery.LaunchPad.SignalR](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.SignalR)

## Namespaces

### Rocket.Surgery.LaunchPad.AspNetCore.SignalR

- [SignalREventHost](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.signalr/signalreventhost.md) -- `class` `static` -- Registers and maps the hub of an event host over SignalR. The code LaunchPad's analyzer writes for the host calls it.
- [SignalRPusher<THub, TEvent>](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.signalr/signalrpusher-2.md) -- `class` `sealed` -- Pushes one event to the clients of one event host, by calling the client's method named after it with the event and its CloudEvents attributes. The code LaunchPad's analyzer writes for the host registers it.
