# IdempotencyBehavior

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.715`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.074a5a1bb1e5d06e77e73c71b7aafc052974fc50/foundation/src/Foundation/Idempotency/IdempotencyBehavior.cs)

What LaunchPad's idempotency behavior does with a request that has a key (docs/adr/0016-idempotency-is-a-mediator-behavior.md). The behavior itself is written into each Keryx host, as this package doesn't depend on Keryx, and only calls this.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public static class IdempotencyBehavior
{
    // ...
}
```

## Methods

- [HandleAsync(TRequest, string, Func<CancellationToken, ValueTask<TResponse>>, IIdempotentRequest<TRequest, TResponse>, IIdempotencyStore, JsonSerializerOptions, IdempotencyOptions?, IIdempotencyScope?, ILogger?, TimeProvider?, CancellationToken)](/LaunchPad/api/rocket.surgery.launchpad.foundation/idempotencybehavior/methods.md#handleasync-trequest-string-func-cancellationtoken-valuetask-tresponse-iidempotentrequest-trequest-tresponse-iidempotencystore-jsonserializeroptions-idempotencyoptions-iidempotencyscope-ilogger-timeprovider-cancellationtoken) : `ValueTask<TResponse>` `static` -- Answers a request whose key was seen before with the response stored for it, and runs the handler of any other and stores what it answers. A handler that throws or refuses the caller stores nothing and releases the key. A request whose key is empty runs as one without a key.
