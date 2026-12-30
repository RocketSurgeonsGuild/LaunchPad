# EventHostAuthorization

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3703/api/rocket.surgery.launchpad.aspnetcore.md)
- Version: `2.0.1-pr.1499`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3703-merge.Sha.da2aa7de46c9d06c8d3d4f0bbc02089e1ca9cc83/src/AspNetCore/EventHostAuthorization.cs)

Authorizes the endpoint of an event host. The code LaunchPad's analyzer writes for the host calls it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AspNetCore;

public static class EventHostAuthorization
{
    // ...
}
```

## Methods

- [KeepDefaultPolicy(IEndpointConventionBuilder)](/LaunchPad/pr-preview/pr-3703/api/rocket.surgery.launchpad.aspnetcore/eventhostauthorization/methods.md#keepdefaultpolicy-iendpointconventionbuilder) `static` -- Keeps the application's default policy on an endpoint that asks for it, whatever else is asked for. ASP.NET Core leaves the default policy out where an endpoint or its group has an `Authorization.AuthorizationPolicy` of its own, such as one written with `RequireAuthorization(policy => ...)`, so asking for more would let in clients that aren't signed in.
