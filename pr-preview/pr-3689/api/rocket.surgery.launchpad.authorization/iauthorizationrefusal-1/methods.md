# IAuthorizationRefusal<TResponse> Methods

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3689/api/rocket.surgery.launchpad.authorization.md)
- Type: [IAuthorizationRefusal<TResponse>](/LaunchPad/pr-preview/pr-3689/api/rocket.surgery.launchpad.authorization/iauthorizationrefusal-1.md)
- Kind: `Methods`
- Members: `2`

Makes the response that refuses a request: its `Foundation.Unauthorized` or its `Foundation.Forbidden` case. Without one registered for a response, a refusal throws `Foundation.NotAuthenticatedException` or `Foundation.NotAuthorizedException`.

<a id="create"></a>
<a id="create-unauthorized"></a>

## Create(Unauthorized)

- Name: `Create(Unauthorized)`
- Modifiers: `abstract`
- Returns: `TResponse`

Makes the response for a caller who isn't signed in.

```csharp
public interface IAuthorizationRefusal<TResponse>
{
    public abstract TResponse Create(
        Unauthorized problem)
    {
        // ...
    }
}
```

## Parameters

- `problem` (`Unauthorized`)
  The case.

## Returns

`TResponse` -- The response.

<a id="create-forbidden"></a>

## Create(Forbidden)

- Name: `Create(Forbidden)`
- Modifiers: `abstract`
- Returns: `TResponse`

Makes the response for a caller who may not send the request.

```csharp
public interface IAuthorizationRefusal<TResponse>
{
    public abstract TResponse Create(
        Forbidden problem)
    {
        // ...
    }
}
```

## Parameters

- `problem` (`Forbidden`)
  The case.

## Returns

`TResponse` -- The response.
