# EventDirection

- Kind: `enum`
- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/api/rocket.surgery.launchpad.events.md)
- Version: `2.0.1-beta.751`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.322d59be141926fe010369c13d6d6163747c6c2f/eventing/src/Events/EventDirection.cs)

Which way an event goes, as the application that lists it sees it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public enum EventDirection
```

## Enum Members

| Name | Value | Description |
| --- | --- | --- |
| Send | 0 | The application sends it. |
| Receive | 1 | The application receives it. |
