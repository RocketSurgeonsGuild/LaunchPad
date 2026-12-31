# AuthorizationInstrumentation Properties

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/api/rocket.surgery.launchpad.authorization.md)
- Type: [AuthorizationInstrumentation](/LaunchPad/api/rocket.surgery.launchpad.authorization/authorizationinstrumentation.md)
- Kind: `Properties`
- Members: `1`

The metrics of access rules. The counter `launchpad.authorization.refusals` counts the refused requests by request, rule and reason. It doesn't say who was refused, which would make a time series for each caller; the log does. A refusal is also an event on the current span.

<a id="meter"></a>

## Meter

- Name: `Meter`
- Modifiers: `static` `get`
- Returns: `Meter`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.074a5a1bb1e5d06e77e73c71b7aafc052974fc50/foundation/src/Authorization/AuthorizationInstrumentation.cs#L27)

The meter.

```csharp
public static Meter Meter { get; }
```
