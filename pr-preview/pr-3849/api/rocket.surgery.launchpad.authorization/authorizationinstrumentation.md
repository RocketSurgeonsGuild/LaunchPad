# AuthorizationInstrumentation

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1590`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/foundation/src/Authorization/AuthorizationInstrumentation.cs)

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

- [Meter](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.authorization/authorizationinstrumentation/properties.md#meter) : `Meter` `static` `get` -- The meter.

## Fields

- [Name](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.authorization/authorizationinstrumentation/fields.md#name) : `string` `static` -- The name of the meter.
