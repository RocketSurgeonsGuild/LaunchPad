# AuthorizationInstrumentation

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1522`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3794-merge.Sha.62692baa2ca1ec8fe8c93736580a3c230de85c0a/foundation/src/Authorization/AuthorizationInstrumentation.cs)

The metrics of access rules. The counter `launchpad.authorization.refusals` counts the refused requests by request, rule and reason. It doesn't say who was refused, which would make a time series for each caller; the log does. A refusal is also an event on the current span.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public static class AuthorizationInstrumentation
{
    // ...
}
```

## Remarks

Nothing is recorded until a listener subscribes: `AddMeter(AuthorizationInstrumentation.Name)` with OpenTelemetry.

## Properties

- [Meter](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.authorization/authorizationinstrumentation/properties.md#meter) : `Meter` `static` `get` -- The meter.

## Fields

- [Name](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.authorization/authorizationinstrumentation/fields.md#name) : `string` `static` -- The name of the meter.
