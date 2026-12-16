# IIdempotentRequest<TRequest, TResponse> Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3475/api/rocket.surgery.launchpad.foundation.md)
- Type: [IIdempotentRequest<TRequest, TResponse>](/LaunchPad/pr-preview/pr-3475/api/rocket.surgery.launchpad.foundation/iidempotentrequest-2.md)
- Kind: `Properties`
- Members: `1`

What the idempotency behavior needs to know of a request with an `[IdempotencyKey]` member: its key, and how to store and read back its response. LaunchPad's analyzer writes and registers one for every such request, where the request is declared.

<a id="operation"></a>

## Operation

- Name: `Operation`
- Modifiers: `abstract` `get`
- Returns: `string`

The name of the operation, which the key of each of its requests is stored under.

```csharp
public abstract string IIdempotentRequest<TRequest, Operation { get; }
```
