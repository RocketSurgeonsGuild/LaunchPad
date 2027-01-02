namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     A request that must not run twice. Its <see cref="IdempotencyKey" /> is the key the caller sends with each try, bound from the
///     <c>Idempotency-Key</c> header over HTTP; gRPC and GraphQL carry the member as any other. A request whose key the mediator has seen is
///     answered with the response stored for it, and its handler does not run; a request without a key runs as usual
///     (docs/adr/0016-idempotency-is-a-mediator-behavior.md).
/// </summary>
/// <remarks>
///     The idempotency behavior is in the pipeline of the requests that implement this interface and of no other. LaunchPad's analyzer writes
///     the <see cref="IdempotencyKey" /> property into a partial request that declares none; a request that declares it does so with a public
///     property that can be set, which the servers fill.
/// </remarks>
[PublicAPI]
public interface IIdempotent
{
    /// <summary>The key the caller sent, or null or an empty text for none.</summary>
    IdempotencyKey? IdempotencyKey { get; }
}
