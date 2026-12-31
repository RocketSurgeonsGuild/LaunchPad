# EventHostAuthorization Methods

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3833/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [EventHostAuthorization](/LaunchPad/pr-preview/pr-3833/api/rocket.surgery.launchpad.aspnetcore/eventhostauthorization.md)
- Kind: `Methods`
- Members: `1`

Authorizes the endpoint of an event host. The code LaunchPad's analyzer writes for the host calls it.

<a id="keepdefaultpolicy"></a>
<a id="keepdefaultpolicy-iendpointconventionbuilder"></a>

## KeepDefaultPolicy(IEndpointConventionBuilder)

- Name: `KeepDefaultPolicy(IEndpointConventionBuilder)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3833-merge.Sha.f9f328a32093f2d7541f02a3c89d24434b1da161/foundation/src/AspNetCore/EventHostAuthorization.cs#L24-L36)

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
