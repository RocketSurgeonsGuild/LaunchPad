# IUnprocessableEntityResult<TResult>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3816/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1552`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3816-merge.Sha.a495d1c17580ed2c3822ea7e76e2e343c0d0ee47/foundation/src/Foundation/IUnprocessableEntityResult.cs)

Makes the `TResult` a validated request answers when its validator rejects it: the result union's [UnprocessableEntity](/LaunchPad/pr-preview/pr-3816/api/rocket.surgery.launchpad.foundation/unprocessableentity.md) case. LaunchPad's analyzer writes and registers one for the response of every validated request, and the validation behavior resolves it, so a handler never sees an invalid request.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public interface IUnprocessableEntityResult<TResult>
{
    // ...
}
```

## Type Parameters

- `TResult` -- The response of the request, or the item of a stream request: a union with an [UnprocessableEntity](/LaunchPad/pr-preview/pr-3816/api/rocket.surgery.launchpad.foundation/unprocessableentity.md) case.

## Methods

- [Create(UnprocessableEntity)](/LaunchPad/pr-preview/pr-3816/api/rocket.surgery.launchpad.foundation/iunprocessableentityresult-1/methods.md#create-unprocessableentity) : `TResult` `abstract` -- Makes the result that carries the validation failures.
