# EventDirection

- Kind: `enum`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3559/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1461`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3559-merge.Sha.93c92ba41fd24bcc835898f861f57e8c2033c267/src/Foundation.Events/EventDirection.cs)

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
