# EventHostAuthorization Methods

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3595/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [EventHostAuthorization](/LaunchPad/pr-preview/pr-3595/api/rocket.surgery.launchpad.aspnetcore/eventhostauthorization.md)
- Kind: `Methods`
- Members: `1`

Authorizes the endpoint of an event host. The code LaunchPad's analyzer writes for the host calls it.

<a id="keepdefaultpolicy"></a>
<a id="keepdefaultpolicy-iendpointconventionbuilder"></a>

## KeepDefaultPolicy(IEndpointConventionBuilder)

- Name: `KeepDefaultPolicy(IEndpointConventionBuilder)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3595-merge.Sha.99bba0756458f4014a6c67955c5a8e2e3bc482cd/src/AspNetCore/EventHostAuthorization.cs#L24-L36)

Keeps the application's default policy on an endpoint that asks for it, whatever else is asked for. ASP.NET Core leaves the default policy out where an endpoint or its group has an `Authorization.AuthorizationPolicy` of its own, such as one written with `RequireAuthorization(policy => ...)`, so asking for more would let in clients that aren't signed in.

```csharp
public static class EventHostAuthorization
{
    public static void KeepDefaultPolicy(
        IEndpointConventionBuilder endpoint)
    {
        // ...
    }
}
```

## Parameters

- `endpoint` (`IEndpointConventionBuilder`)
  The endpoint.
