# EventHostAccess

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization.AspNetCore](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.authorization.aspnetcore.md)
- Version: `2.0.1-pr.1590`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.AspNetCore`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/foundation/src/Authorization.AspNetCore/EventHostAccess.cs)

Guards the endpoint of an event host with the access rules on its class. The code LaunchPad's analyzer writes for the host calls it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization.AspNetCore;

public static class EventHostAccess
{
    // ...
}
```

## Methods

- [RequireAccess(IEndpointConventionBuilder, Type)](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.authorization.aspnetcore/eventhostaccess/methods.md#requireaccess-iendpointconventionbuilder-type) `static` -- Lets a client connect only when it meets the access rules of the event host, beside whatever else guards the endpoint. It does nothing for a host without a rule.
