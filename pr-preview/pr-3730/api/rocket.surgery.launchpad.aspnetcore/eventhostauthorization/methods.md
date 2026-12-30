# EventHostAuthorization Methods

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [EventHostAuthorization](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.aspnetcore/eventhostauthorization.md)
- Kind: `Methods`
- Members: `1`

Authorizes the endpoint of an event host. The code LaunchPad's analyzer writes for the host calls it.

<a id="keepdefaultpolicy"></a>
<a id="keepdefaultpolicy-iendpointconventionbuilder"></a>

## KeepDefaultPolicy(IEndpointConventionBuilder)

- Name: `KeepDefaultPolicy(IEndpointConventionBuilder)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3730-merge.Sha.7a6c757b4eaeae18096e9a0a35d2b7a6ec1a9982/foundation/src/AspNetCore/EventHostAuthorization.cs#L24-L36)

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
