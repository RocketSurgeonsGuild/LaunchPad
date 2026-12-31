# AccessEndpointConventionBuilderExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization.AspNetCore](/LaunchPad/pr-preview/pr-3826/api/rocket.surgery.launchpad.authorization.aspnetcore.md)
- Type: [AccessEndpointConventionBuilderExtensions](/LaunchPad/pr-preview/pr-3826/api/rocket.surgery.launchpad.authorization.aspnetcore/accessendpointconventionbuilderextensions.md)
- Kind: `Methods`
- Members: `3`

Puts the access rules of a request on an endpoint.

<a id="requireaccessof"></a>
<a id="requireaccessof-routehandlerbuilder"></a>

## RequireAccessOf(RouteHandlerBuilder)

- Name: `RequireAccessOf(RouteHandlerBuilder)`
- Modifiers: `extension`
- Returns: `RouteHandlerBuilder`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3826-merge.Sha.173bc91969bc1d5942057b51656ace6c13966b02/foundation/src/Authorization.AspNetCore/AccessEndpointConventionBuilderExtensions.cs)

Lets a caller use the endpoint only when they may send a request of this type, as `AspNetCore.RequireAccessOfAttribute`1` does.

```csharp
public static class AccessEndpointConventionBuilderExtensions
{
    public static RouteHandlerBuilder RequireAccessOf<TRequest>(
        this RouteHandlerBuilder builder)
    {
        // ...
    }
}
```

## Parameters

- `builder` (`RouteHandlerBuilder`)
  The endpoint.

## Returns

`RouteHandlerBuilder` -- The endpoint.

<a id="requireaccessof-routegroupbuilder"></a>

## RequireAccessOf(RouteGroupBuilder)

- Name: `RequireAccessOf(RouteGroupBuilder)`
- Modifiers: `extension`
- Returns: `RouteGroupBuilder`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3826-merge.Sha.173bc91969bc1d5942057b51656ace6c13966b02/foundation/src/Authorization.AspNetCore/AccessEndpointConventionBuilderExtensions.cs)

Lets a caller use the endpoints of the group only when they may send a request of this type, as `AspNetCore.RequireAccessOfAttribute`1` does.

```csharp
public static class AccessEndpointConventionBuilderExtensions
{
    public static RouteGroupBuilder RequireAccessOf<TRequest>(
        this RouteGroupBuilder builder)
    {
        // ...
    }
}
```

## Parameters

- `builder` (`RouteGroupBuilder`)
  The group.

## Returns

`RouteGroupBuilder` -- The group.

<a id="requireaccessof-iendpointconventionbuilder"></a>

## RequireAccessOf(IEndpointConventionBuilder)

- Name: `RequireAccessOf(IEndpointConventionBuilder)`
- Modifiers: `extension`
- Returns: `IEndpointConventionBuilder`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3826-merge.Sha.173bc91969bc1d5942057b51656ace6c13966b02/foundation/src/Authorization.AspNetCore/AccessEndpointConventionBuilderExtensions.cs)

Lets a caller use what was mapped, all of a gRPC service or a SignalR hub for example, only when they may send a request of this type, as `AspNetCore.RequireAccessOfAttribute`1` does.

```csharp
public static class AccessEndpointConventionBuilderExtensions
{
    public static IEndpointConventionBuilder RequireAccessOf<TRequest>(
        this IEndpointConventionBuilder builder)
    {
        // ...
    }
}
```

## Parameters

- `builder` (`IEndpointConventionBuilder`)
  What was mapped.

## Returns

`IEndpointConventionBuilder` -- What was mapped.
