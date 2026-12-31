# EventHostAuthorization

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.aspnetcore.md)
- Version: `2.0.1-pr.1796`
- Namespace: `Rocket.Surgery.LaunchPad.AspNetCore`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.c595880d89d2626669e342618b94c00ad97015ac/foundation/src/AspNetCore/EventHostAuthorization.cs)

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

- [KeepDefaultPolicy(IEndpointConventionBuilder)](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.aspnetcore/eventhostauthorization/methods.md#keepdefaultpolicy-iendpointconventionbuilder) `static` -- Keeps the application's default policy on an endpoint that asks for it, whatever else is asked for. ASP.NET Core leaves the default policy out where an endpoint or its group has an `Authorization.AuthorizationPolicy` of its own, such as one written with `RequireAuthorization(policy => ...)`, so asking for more would let in clients that aren't signed in.
