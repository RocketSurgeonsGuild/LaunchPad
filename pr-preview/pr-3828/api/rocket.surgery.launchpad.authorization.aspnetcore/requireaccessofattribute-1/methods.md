# RequireAccessOfAttribute<TRequest> Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization.AspNetCore](/LaunchPad/pr-preview/pr-3828/api/rocket.surgery.launchpad.authorization.aspnetcore.md)
- Type: [RequireAccessOfAttribute<TRequest>](/LaunchPad/pr-preview/pr-3828/api/rocket.surgery.launchpad.authorization.aspnetcore/requireaccessofattribute-1.md)
- Kind: `Methods`
- Members: `2`

Lets a caller use an endpoint only when they may send a request of this type: the access rules of the request are checked at the endpoint, before anything of the call is read. Put it on a controller's action, a method of a gRPC service or of a SignalR hub, or a Minimal API handler; [AccessEndpointConventionBuilderExtensions](/LaunchPad/pr-preview/pr-3828/api/rocket.surgery.launchpad.authorization.aspnetcore/accessendpointconventionbuilderextensions.md) does the same for an endpoint that is mapped.

<a id="getrequirements"></a>

## GetRequirements

- Name: `GetRequirements`
- Returns: `IEnumerable<IAuthorizationRequirement>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3828-merge.Sha.0a3b373f2d96677d2345448485586ef7e60068b3/foundation/src/Authorization.AspNetCore/RequireAccessOfAttribute.cs#L29)

Returns `Authorization.IAuthorizationRequirement` that should be satisfied for authorization.

```csharp
public sealed class RequireAccessOfAttribute<TRequest>
{
    public IEnumerable<IAuthorizationRequirement> GetRequirements()
    {
        // ...
    }
}
```

## Returns

`IEnumerable<IAuthorizationRequirement>` -- `Authorization.IAuthorizationRequirement` used for authorization.

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3828-merge.Sha.0a3b373f2d96677d2345448485586ef7e60068b3/foundation/src/Authorization.AspNetCore/RequireAccessOfAttribute.cs#L35)

Returns a string that represents the current object.

```csharp
public sealed class RequireAccessOfAttribute<TRequest>
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.
