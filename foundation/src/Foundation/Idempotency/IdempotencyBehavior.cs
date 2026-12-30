using System.ComponentModel;
using System.Text.Json;

using Microsoft.Extensions.Logging;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     What LaunchPad's idempotency behavior does with a request that has a key (docs/adr/0016-idempotency-is-a-mediator-behavior.md). The
///     behavior itself is written into each Keryx host, as this package doesn't depend on Keryx, and only calls this.
/// </summary>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class IdempotencyBehavior
{
    /// <summary>
    ///     Answers a request whose key was seen before with the response stored for it, and runs the handler of any other and stores what it
    ///     answers. A handler that throws or refuses the caller stores nothing and releases the key. A request whose key is empty runs as one without
    ///     a key.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="key">The key its caller sent.</param>
    /// <param name="next">Runs the rest of the pipeline.</param>
    /// <param name="idempotent">What reads and writes the request's responses.</param>
    /// <param name="store">Where the entries are.</param>
    /// <param name="json">The application's JSON options.</param>
    /// <param name="options">How long an entry is kept: the defaults of <see cref="IdempotencyOptions" /> when null.</param>
    /// <param name="scope">Names the caller the key belongs to, if anything does.</param>
    /// <param name="logger">Where to say that a response could not be stored, if anywhere.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <typeparam name="TRequest">The request.</typeparam>
    /// <typeparam name="TResponse">Its response.</typeparam>
    /// <returns>The response.</returns>
    /// <remarks>
    ///     Two misuses of a key are answered through the response's cases, as the IETF draft for the <c>Idempotency-Key</c> header says, and the
    ///     handler does not run: a key sent again with a request whose JSON, without the key, differs from the first is answered with
    ///     <see cref="UnprocessableEntity" /> (422), and a key whose first request is still running with <see cref="Conflict" /> (409). A key of more
    ///     than 255 characters, with a control character in it, or that isn't valid Unicode is answered with <see cref="UnprocessableEntity" /> too.
    /// </remarks>
    public static async ValueTask<TResponse> HandleAsync<TRequest, TResponse>(
        TRequest request,
        string key,
        Func<CancellationToken, ValueTask<TResponse>> next,
        IIdempotentRequest<TRequest, TResponse> idempotent,
        IIdempotencyStore store,
        JsonSerializerOptions json,
        IdempotencyOptions? options,
        IIdempotencyScope? scope,
        ILogger? logger,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(idempotent);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(json);

        // The header without a value, or a string of a .proto that wasn't set: the caller sent no key.
        if (key.Length == 0) return await next(cancellationToken).ConfigureAwait(false);
        if (IdempotencyKeys.Problem(key) is { } problem) return idempotent.KeyReused(new(problem));

        var expiration = ( options ?? new() ).Expiration;
        var hash = idempotent.Hash(request, json);
        var storeKey = IdempotencyKeys.StoreKey(idempotent.Operation, scope?.GetScope(), key);
        var running = IdempotencyEntry.Running(hash);
        var entry = await store.GetAsync(storeKey, cancellationToken).ConfigureAwait(false);
        if (entry is { } found && Answer(idempotent, json, found, hash, out var answer)) return answer;

        // An entry this behavior can't read (one written before, or of a case the response no longer has) is replaced.
        var begun = entry is { } unreadable
            ? await store.TryReplaceAsync(storeKey, unreadable, running, expiration, cancellationToken).ConfigureAwait(false)
            : await store.TryAddAsync(storeKey, running, expiration, cancellationToken).ConfigureAwait(false);
        if (!begun)
        {
            // Another request with the key began in between: it is still running, or was answered just now.
            return await store.GetAsync(storeKey, cancellationToken).ConfigureAwait(false) is { } added && Answer(idempotent, json, added, hash, out var other)
                ? other
                : idempotent.KeyInUse(KeyInUse());
        }

        TResponse response;
        try
        {
            response = await next(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // A handler that throws stores nothing, and releases the key, so a retry runs.
            await store.RemoveAsync(storeKey, CancellationToken.None).ConfigureAwait(false);
            throw;
        }

        // The work is done: the answer is stored, or the key released, even when the caller went away meanwhile (its token cancelled), or the
        // entry would stay running and every retry with the key would be answered Conflict until it expires.
        if (idempotent.Write(response, json) is not { } written)
        {
            await store.RemoveAsync(storeKey, CancellationToken.None).ConfigureAwait(false);
            return response;
        }

        try
        {
            await store.SetAsync(storeKey, IdempotencyEntry.Answered(hash, written), expiration, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            // Too large for the store, or the store is gone. The work is done, so its caller gets the answer all the same.
            if (logger is { }) IdempotencyLog.ResponseNotStored(logger, idempotent.Operation, exception);
        }

        return response;
    }

    // What a key that has an entry is answered with: false when the entry can't be read, and the request runs.
    private static bool Answer<TRequest, TResponse>(
        IIdempotentRequest<TRequest, TResponse> idempotent,
        JsonSerializerOptions json,
        ReadOnlyMemory<byte> entry,
        string hash,
        [MaybeNullWhen(false)] out TResponse answer
    )
    {
        var opened = IdempotencyEntry.Open(entry);
        if (opened.Hash is null)
        {
            answer = default;
            return false;
        }

        if (!string.Equals(opened.Hash, hash, StringComparison.Ordinal))
        {
            answer = idempotent.KeyReused(new("The idempotency key was sent before with a different request."));
            return true;
        }

        if (opened.Response is not { } response)
        {
            answer = idempotent.KeyInUse(KeyInUse());
            return true;
        }

        try
        {
            return idempotent.TryRead(response, json, out answer);
        }
        catch (Exception exception) when (exception is not NotSupportedException)
        {
            // The case has other members than when the response was stored, or a constructor that doesn't take what it had. A type that isn't in the
            // application's JSON context is a mistake, which stays one.
            answer = default;
            return false;
        }
    }

    private static Conflict KeyInUse() => new("The request first sent with this idempotency key is still running; send it again once it is answered.");
}
