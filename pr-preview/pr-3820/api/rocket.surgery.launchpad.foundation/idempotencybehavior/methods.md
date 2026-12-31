# IdempotencyBehavior Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation.md)
- Type: [IdempotencyBehavior](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/idempotencybehavior.md)
- Kind: `Methods`
- Members: `1`

What LaunchPad's idempotency behavior does with a request that has a key (docs/adr/0016-idempotency-is-a-mediator-behavior.md). The behavior itself is written into each Keryx host, as this package doesn't depend on Keryx, and only calls this.

<a id="handleasync"></a>
<a id="handleasync-trequest-string-func-cancellationtoken-valuetask-tresponse-iidempotentrequest-trequest-tresponse-iidempotencystore-jsonserializeroptions-idempotencyoptions-iidempotencyscope-ilogger-timeprovider-cancellationtoken"></a>

## HandleAsync(TRequest, string, Func<CancellationToken, ValueTask<TResponse>>, IIdempotentRequest<TRequest, TResponse>, IIdempotencyStore, JsonSerializerOptions, IdempotencyOptions?, IIdempotencyScope?, ILogger?, TimeProvider?, CancellationToken)

- Name: `HandleAsync(TRequest, string, Func<CancellationToken, ValueTask<TResponse>>, IIdempotentRequest<TRequest, TResponse>, IIdempotencyStore, JsonSerializerOptions, IdempotencyOptions?, IIdempotencyScope?, ILogger?, TimeProvider?, CancellationToken)`
- Modifiers: `static`
- Returns: `ValueTask<TResponse>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3820-merge.Sha.311dd8b3f75ab962a9516293f40e38d9bbc4b74d/foundation/src/Foundation/Idempotency/IdempotencyBehavior.cs#L60-L185)

Answers a request whose key was seen before with the response stored for it, and runs the handler of any other and stores what it answers. A handler that throws or refuses the caller stores nothing and releases the key. A request whose key is empty runs as one without a key.

```csharp
public static class IdempotencyBehavior
{
    public static ValueTask<TResponse> HandleAsync<TRequest, TResponse>(
        TRequest request,
        string key,
        Func<CancellationToken, ValueTask<TResponse>> next,
        IIdempotentRequest<TRequest, TResponse> idempotent,
        IIdempotencyStore store,
        JsonSerializerOptions json,
        IdempotencyOptions? options,
        IIdempotencyScope? scope,
        ILogger? logger,
        TimeProvider? time,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `request` (`TRequest`)
  The request.
- `key` (`string`)
  The key its caller sent.
- `next` (`Func<CancellationToken, ValueTask<TResponse>>`)
  Runs the rest of the pipeline.
- `idempotent` ([IIdempotentRequest<TRequest, TResponse>](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/iidempotentrequest-2.md))
  What reads and writes the request's responses.
- `store` ([IIdempotencyStore](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/iidempotencystore.md))
  Where the entries are.
- `json` (`JsonSerializerOptions`)
  The application's JSON options.
- `options` ([IdempotencyOptions?](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/idempotencyoptions.md))
  How long a key is in use and a response is kept: the defaults of [IdempotencyOptions](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/idempotencyoptions.md) when null.
- `scope` ([IIdempotencyScope?](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/iidempotencyscope.md))
  Names the caller the key belongs to, if anything does.
- `logger` (`ILogger?`)
  Where to say what became of a key, if anywhere.
- `time` (`TimeProvider?`)
  The clock a handler's time is taken with: the system's when null.
- `cancellationToken` (`CancellationToken`)
  The cancellation token.

## Returns

`ValueTask<TResponse>` -- The response.

## Exceptions

- `InvalidOperationException` -- The scope can't tell the caller from others. Nothing was looked up, and the handler didn't run.

## Remarks

Two misuses of a key are answered through the response's cases, as the IETF draft for the `Idempotency-Key` header says, and the handler does not run: a key sent again with a request whose JSON, without the key, differs from the first is answered with [UnprocessableEntity](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/unprocessableentity.md) (422), and a key whose first request is still running with [Conflict](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/conflict.md) (409). A key of more than 255 characters, with a control character in it, or that isn't valid Unicode is answered with [UnprocessableEntity](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/unprocessableentity.md) too.
