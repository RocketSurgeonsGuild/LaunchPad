# EventHostAccess Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization.AspNetCore](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.authorization.aspnetcore.md)
- Type: [EventHostAccess](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.authorization.aspnetcore/eventhostaccess.md)
- Kind: `Methods`
- Members: `1`

Guards the endpoint of an event host with the access rules on its class. The code LaunchPad's analyzer writes for the host calls it.

<a id="requireaccess"></a>
<a id="requireaccess-iendpointconventionbuilder-type"></a>

## RequireAccess(IEndpointConventionBuilder, Type)

- Name: `RequireAccess(IEndpointConventionBuilder, Type)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.45f41ca22bfff6c9e0ba48e6f102f93ef49436c0/foundation/src/Authorization.AspNetCore/EventHostAccess.cs#L26-L48)

Lets a client connect only when it meets the access rules of the event host, beside whatever else guards the endpoint. It does nothing for a host without a rule.

```csharp
public static class EventHostAccess
{
    public static void RequireAccess(
        IEndpointConventionBuilder endpoint,
        Type eventHost)
    {
        // ...
    }
}
```

## Parameters

- `endpoint` (`IEndpointConventionBuilder`)
  The endpoint.
- `eventHost` (`Type`)
  The class of the event host. It is static, so it can't be a type argument.
