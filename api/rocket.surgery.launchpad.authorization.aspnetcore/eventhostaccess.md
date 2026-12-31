# EventHostAccess

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization.AspNetCore](/LaunchPad/api/rocket.surgery.launchpad.authorization.aspnetcore.md)
- Version: `2.0.1-beta.741`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.AspNetCore`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.463e46d07500b9bdbdd83d7e5487d387306b94fe/foundation/src/Authorization.AspNetCore/EventHostAccess.cs)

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

- [RequireAccess(IEndpointConventionBuilder, Type)](/LaunchPad/api/rocket.surgery.launchpad.authorization.aspnetcore/eventhostaccess/methods.md#requireaccess-iendpointconventionbuilder-type) `static` -- Lets a client connect only when it meets the access rules of the event host, beside whatever else guards the endpoint. It does nothing for a host without a rule.
