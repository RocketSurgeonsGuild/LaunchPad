# AuthorizationCheck Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.authorization.md)
- Type: [AuthorizationCheck](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.authorization/authorizationcheck.md)
- Kind: `Methods`
- Members: `3`

Refuses a request whose access rules its caller doesn't meet, in every pipeline of every application that has this package, before any other behavior runs ( `docs/adr/0022-a-request-states-who-may-send-it.md`).

<a id="handle"></a>
<a id="handle-trequest-tnext-accessguard-cancellationtoken-iauthorizationrefusal-tresponse"></a>

## Handle(TRequest, TNext, AccessGuard, CancellationToken, IAuthorizationRefusal<TResponse>)

- Name: `Handle(TRequest, TNext, AccessGuard, CancellationToken, IAuthorizationRefusal<TResponse>)`
- Modifiers: `static`
- Returns: `ValueTask<TResponse>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3796-merge.Sha.f00a50cf820ceb5e7d1d3c77b38f2323a7174728/foundation/src/Authorization/AuthorizationCheck.cs)

Checks a request with a response.

```csharp
public static class AuthorizationCheck
{
    public static ValueTask<TResponse> Handle<TRequest, TResponse, TNext>(
        TRequest request,
        TNext next,
        AccessGuard guard,
        CancellationToken cancellationToken,
        IAuthorizationRefusal<TResponse>? refusal = null)
    {
        // ...
    }
}
```

## Parameters

- `request` (`TRequest`)
  The request.
- `next` (`TNext`)
  The rest of the pipeline.
- `guard` ([AccessGuard](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.authorization/accessguard.md))
  Decides about the request.
- `cancellationToken` (`CancellationToken`)
  Cancels the request.
- `refusal` ([IAuthorizationRefusal<TResponse>](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.authorization/iauthorizationrefusal-1.md)) `optional`
  Makes the response of a refusal.

## Returns

`ValueTask<TResponse>` -- The response.

<a id="handle-trequest-tnext-accessguard-cancellationtoken"></a>

## Handle(TRequest, TNext, AccessGuard, CancellationToken)

- Name: `Handle(TRequest, TNext, AccessGuard, CancellationToken)`
- Modifiers: `static`
- Returns: `ValueTask`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3796-merge.Sha.f00a50cf820ceb5e7d1d3c77b38f2323a7174728/foundation/src/Authorization/AuthorizationCheck.cs)

Checks a request with no response.

```csharp
public static class AuthorizationCheck
{
    public static ValueTask Handle<TRequest, TNext>(
        TRequest request,
        TNext next,
        AccessGuard guard,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `request` (`TRequest`)
  The request.
- `next` (`TNext`)
  The rest of the pipeline.
- `guard` ([AccessGuard](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.authorization/accessguard.md))
  Decides about the request.
- `cancellationToken` (`CancellationToken`)
  Cancels the request.

## Returns

`ValueTask` -- A task that completes when the request was handled.

<a id="handleasync"></a>
<a id="handleasync-trequest-tnext-accessguard-cancellationtoken"></a>

## HandleAsync(TRequest, TNext, AccessGuard, CancellationToken)

- Name: `HandleAsync(TRequest, TNext, AccessGuard, CancellationToken)`
- Modifiers: `static`
- Returns: `IAsyncEnumerable<TItem>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3796-merge.Sha.f00a50cf820ceb5e7d1d3c77b38f2323a7174728/foundation/src/Authorization/AuthorizationCheck.cs#L112-L120)

Checks a stream request when its first item is asked for.

```csharp
public static class AuthorizationCheck
{
    public static IAsyncEnumerable<TItem> HandleAsync<TRequest, TItem, TNext>(
        TRequest request,
        TNext next,
        AccessGuard guard,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `request` (`TRequest`)
  The request.
- `next` (`TNext`)
  The rest of the pipeline.
- `guard` ([AccessGuard](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.authorization/accessguard.md))
  Decides about the request.
- `cancellationToken` (`CancellationToken`)
  Cancels the stream.

## Returns

`IAsyncEnumerable<TItem>` -- The items.
