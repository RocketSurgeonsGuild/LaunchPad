# RequireAccessOfAttribute<TRequest> Constructors

- Package: [Rocket.Surgery.LaunchPad.Authorization.AspNetCore](/LaunchPad/pr-preview/pr-3695/api/rocket.surgery.launchpad.authorization.aspnetcore.md)
- Type: [RequireAccessOfAttribute<TRequest>](/LaunchPad/pr-preview/pr-3695/api/rocket.surgery.launchpad.authorization.aspnetcore/requireaccessofattribute-1.md)
- Kind: `Constructors`
- Members: `1`

Lets a caller use an endpoint only when they may send a request of this type: the access rules of the request are checked at the endpoint, before anything of the call is read. Put it on a controller's action, a method of a gRPC service or of a SignalR hub, or a Minimal API handler; [AccessEndpointConventionBuilderExtensions](/LaunchPad/pr-preview/pr-3695/api/rocket.surgery.launchpad.authorization.aspnetcore/accessendpointconventionbuilderextensions.md) does the same for an endpoint that is mapped.

<a id="constructor"></a>

## RequireAccessOfAttribute

- Name: `Constructor`

```csharp
public sealed class RequireAccessOfAttribute<TRequest>
{
    public RequireAccessOfAttribute()
    {
        // ...
    }
}
```
