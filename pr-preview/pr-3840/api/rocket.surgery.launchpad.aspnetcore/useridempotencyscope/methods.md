# UserIdempotencyScope Methods

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [UserIdempotencyScope](/LaunchPad/pr-preview/pr-3840/api/rocket.surgery.launchpad.aspnetcore/useridempotencyscope.md)
- Kind: `Methods`
- Members: `2`

The default `Foundation.IIdempotencyScope` of an ASP.NET Core application: the user of the current request, by the issuer and the value of the `ClaimTypes.NameIdentifier` claim or else the `sub` claim. A user who is signed in without one is `IdempotencyCaller.Unknown`, so a request with a key fails. A request nobody is signed in for has no caller, and its key belongs to the operation alone. Code that runs outside an HTTP request, or on a connection (a WebSocket or a SignalR hub) whose request nobody signed in for, may have a user this scope doesn't know, so there the caller is `IdempotencyCaller.Unknown` too.

<a id="callerof"></a>
<a id="callerof-claimsprincipal"></a>

## CallerOf(ClaimsPrincipal)

- Name: `CallerOf(ClaimsPrincipal)`
- Modifiers: `static`
- Returns: `IdempotencyCaller`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3840-merge.Sha.eb774a7df4a0f4a8f41b50ef65c7b0333d7f1a99/foundation/src/AspNetCore/Idempotency/UserIdempotencyScope.cs#L44-L50)

Names a user as this scope does, for a scope of the application's own that knows the user from somewhere else, such as the connection of a SignalR hub.

```csharp
public sealed class UserIdempotencyScope
{
    public static IdempotencyCaller CallerOf(
        ClaimsPrincipal user)
    {
        // ...
    }
}
```

## Parameters

- `user` (`ClaimsPrincipal`)
  The user.

## Returns

`IdempotencyCaller` -- The caller: `IdempotencyCaller.Unknown` where an authenticated identity has no ID, and `IdempotencyCaller.Anonymous` where no identity is authenticated.

<a id="getcaller"></a>

## GetCaller

- Name: `GetCaller`
- Returns: `IdempotencyCaller`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3840-merge.Sha.eb774a7df4a0f4a8f41b50ef65c7b0333d7f1a99/foundation/src/AspNetCore/Idempotency/UserIdempotencyScope.cs#L26-L30)

The caller of the request being handled: `IdempotencyCaller.Named`, `IdempotencyCaller.Anonymous` where there is none, or `IdempotencyCaller.Unknown` where there is one that can't be told from others, whose request then fails.

```csharp
public sealed class UserIdempotencyScope
{
    public IdempotencyCaller GetCaller()
    {
        // ...
    }
}
```

## Returns

`IdempotencyCaller` -- The caller.
