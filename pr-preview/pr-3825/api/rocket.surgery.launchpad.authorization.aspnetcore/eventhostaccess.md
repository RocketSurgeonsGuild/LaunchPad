# EventHostAccess

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization.AspNetCore](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.authorization.aspnetcore.md)
- Version: `2.0.1-pr.1888`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.AspNetCore`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3825-merge.Sha.2eb4aa6ca855bf890d6ced35911f5ed6ac3b9f27/foundation/src/Authorization.AspNetCore/EventHostAccess.cs)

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

- [RequireAccess(IEndpointConventionBuilder, Type)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.authorization.aspnetcore/eventhostaccess/methods.md#requireaccess-iendpointconventionbuilder-type) `static` -- Lets a client connect only when it meets the access rules of the event host, beside whatever else guards the endpoint. It does nothing for a host without a rule.
