# IUnprocessableEntityResult<TResult> Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.foundation.md)
- Type: [IUnprocessableEntityResult<TResult>](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.foundation/iunprocessableentityresult-1.md)
- Kind: `Methods`
- Members: `1`

Makes the `TResult` a validated request answers when its validator rejects it: the result union's [UnprocessableEntity](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.foundation/unprocessableentity.md) case. LaunchPad's analyzer writes and registers one for the response of every validated request, and the validation behavior resolves it, so a handler never sees an invalid request.

<a id="create"></a>
<a id="create-unprocessableentity"></a>

## Create(UnprocessableEntity)

- Name: `Create(UnprocessableEntity)`
- Modifiers: `abstract`
- Returns: `TResult`

Makes the result that carries the validation failures.

```csharp
public interface IUnprocessableEntityResult<TResult>
{
    public abstract TResult Create(
        UnprocessableEntity problem)
    {
        // ...
    }
}
```

## Parameters

- `problem` ([UnprocessableEntity](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.foundation/unprocessableentity.md))
  The failures, by the path of the member each is about.

## Returns

`TResult` -- The result.
