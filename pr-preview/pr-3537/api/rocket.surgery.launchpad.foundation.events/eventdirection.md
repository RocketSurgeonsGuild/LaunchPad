# EventDirection

- Kind: `enum`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1479`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.abae6e48570bd63837c968fdc03fd431a2ae6fff/src/Foundation.Events/EventDirection.cs)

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
