# EventHostAuthorization

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3705/api/rocket.surgery.launchpad.aspnetcore.md)
- Version: `2.0.1-pr.1564`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3705-merge.Sha.0addd16c214354d97915498d87c0ee74c691457d/src/AspNetCore/EventHostAuthorization.cs)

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

- [KeepDefaultPolicy(IEndpointConventionBuilder)](/LaunchPad/pr-preview/pr-3705/api/rocket.surgery.launchpad.aspnetcore/eventhostauthorization/methods.md#keepdefaultpolicy-iendpointconventionbuilder) `static` -- Keeps the application's default policy on an endpoint that asks for it, whatever else is asked for. ASP.NET Core leaves the default policy out where an endpoint or its group has an `Authorization.AuthorizationPolicy` of its own, such as one written with `RequireAuthorization(policy => ...)`, so asking for more would let in clients that aren't signed in.
