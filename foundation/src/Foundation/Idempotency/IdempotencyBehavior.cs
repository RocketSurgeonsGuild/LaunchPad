using System.ComponentModel;
using System.Security.Claims;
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
    private const int StoreAttempts = 5;

    /// <summary>
    ///     The scope of a host that has none registered: there is no caller, so a key belongs to its operation alone.
    /// </summary>
    public static IIdempotencyScope NoScope { get; } = new OperationScope();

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
    /// <param name="options">How long a key is in use and a response is kept.</param>
    /// <param name="scope">Names the caller the key belongs to: <see cref="NoScope" /> where nothing does.</param>
    /// <param name="logger">Where to say what became of a key.</param>
    /// <param name="time">The clock a handler's time is taken with.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <typeparam name="TRequest">The request.</typeparam>
    /// <typeparam name="TResponse">Its response.</typeparam>
    /// <returns>The response.</returns>
    /// <exception cref="InvalidOperationException">The scope can't tell the caller from others. Nothing was looked up, and the handler didn't run.</exception>
    /// <remarks>
    ///     Two misuses of a key are answered through the response's cases, as the IETF draft for the <c>Idempotency-Key</c> header says, and the
    ///     handler does not run: a key sent again with a request whose JSON, without the key, differs from the first is answered with
    ///     <see cref="UnprocessableEntity" /> (422), and a key whose first request is still running with <see cref="Conflict" /> (409). A key of more
    ///     than 255 characters, with a control character in it, or that isn't valid Unicode is answered with <see cref="UnprocessableEntity" /> too.
    /// </remarks>
    public static async ValueTask<TResponse> HandleAsync<TRequest, TResponse>(
        TRequest request,
        IdempotencyKey key,
        Func<CancellationToken, ValueTask<TResponse>> next,
        IIdempotentRequest<TRequest, TResponse> idempotent,
        IIdempotencyStore store,
        JsonSerializerOptions json,
        IdempotencyOptions options,
        IIdempotencyScope scope,
        ILogger logger,
        TimeProvider time,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(idempotent);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(json);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(time);

        // The header without a value, or a string of a .proto that wasn't set: the caller sent no key.
        if (key.IsDefault) return await next(cancellationToken).ConfigureAwait(false);
        if (key.Problem is { } problem) return idempotent.KeyReused(new(problem));

        // Before anything is looked up: two callers nobody can tell apart would get each other's answers.
        var caller = scope.GetCaller();
        if (caller.IsUnknown) throw new InvalidOperationException(UnknownCaller(idempotent.Operation));

        var hash = idempotent.Hash(request, json);
        var storeKey = IdempotencyKeys.StoreKey(idempotent.Operation, caller.Name, key);
        var running = IdempotencyEntry.Running(hash);
        var entry = await store.GetAsync(storeKey, cancellationToken).ConfigureAwait(false);
        if (entry is { } found && Answer(idempotent, json, found, hash, logger, out var answer)) return answer;

        // Before the key is in use, so that the time since is never shorter than the time it is.
        var begin = time.GetTimestamp();

        // An entry this behavior can't read (one written before, or of a case the response no longer has) is replaced.
        bool begun;
        try
        {
            begun = entry is { } unreadable
                ? await store.TryReplaceAsync(storeKey, unreadable, running, options.InUseExpiration, cancellationToken).ConfigureAwait(false)
                : await store.TryAddAsync(storeKey, running, options.InUseExpiration, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // The entry may be there all the same, where a database committed it and its answer got lost, and no handler will run for it.
            await ReleaseAsync().ConfigureAwait(false);
            throw;
        }

        if (!begun)
        {
            // Another request with the key began in between: it is still running, or was answered just now.
            if (await store.GetAsync(storeKey, cancellationToken).ConfigureAwait(false) is { } added && Answer(idempotent, json, added, hash, logger, out var other)) return other;
            IdempotencyLog.InUse(logger, idempotent.Operation);
            return idempotent.KeyInUse(KeyInUse());
        }

        TResponse response;
        try
        {
            response = await next(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // A handler that throws stores nothing, and releases the key, so a retry runs.
            WarnIfItTookTooLong();
            await ReleaseAsync().ConfigureAwait(false);
            throw;
        }

        WarnIfItTookTooLong();

        // The work is done: its caller gets the answer whatever becomes of the key, and the answer is stored, or the key released, even when the
        // caller went away meanwhile (its token cancelled), or every retry would be answered Conflict for as long as the key is in use.
        try
        {
            if (idempotent.Write(response, json) is not { } written)
            {
                await ReleaseAsync().ConfigureAwait(false);
                return response;
            }

            await StoreAsync(IdempotencyEntry.Answered(hash, written)).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            // Too large for the store, or the store is gone, or the JSON options can't write it.
            IdempotencyLog.ResponseNotStored(logger, idempotent.Operation, exception);
        }

        return response;

        // A handler that took longer may find what the same request, sent again, left. The first answer stays, as somebody may have it already,
        // and an answer takes the place of a request that is still running, which might fail because of what this one did.
        // That request can begin or end between two calls of the store, so it is tried a few times.
        async ValueTask StoreAsync(ReadOnlyMemory<byte> answered)
        {
            ReadOnlyMemory<byte>? current = running;
            for (var attempt = 0; attempt < StoreAttempts; attempt++)
            {
                var stored = current is { } replaced
                    ? await store.TryReplaceAsync(storeKey, replaced, answered, options.Expiration, CancellationToken.None).ConfigureAwait(false)
                    : await store.TryAddAsync(storeKey, answered, options.Expiration, CancellationToken.None).ConfigureAwait(false);
                if (stored) return;

                current = await store.GetAsync(storeKey, CancellationToken.None).ConfigureAwait(false);
                if (current is null) continue;
                var opened = IdempotencyEntry.Open(current.Value);
                if (!string.Equals(opened.Hash, hash, StringComparison.Ordinal)) break;
                if (opened.Response is { }) return;
            }

            IdempotencyLog.KeyTaken(logger, idempotent.Operation);
        }

        // Only its own entry: after the time the key was in use, that of the same request sent again may be there, or the answer to it.
        async ValueTask ReleaseAsync()
        {
            try
            {
                await store.TryRemoveAsync(storeKey, running, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                IdempotencyLog.KeyNotReleased(logger, idempotent.Operation, exception);
            }
        }

        void WarnIfItTookTooLong()
        {
            var elapsed = time.GetElapsedTime(begin);
            if (elapsed >= options.InUseExpiration) IdempotencyLog.TookTooLong(logger, idempotent.Operation, elapsed, options.InUseExpiration);
        }
    }

    // What a key that has an entry is answered with: false when the entry can't be read, and the request runs.
    private static bool Answer<TRequest, TResponse>(
        IIdempotentRequest<TRequest, TResponse> idempotent,
        JsonSerializerOptions json,
        ReadOnlyMemory<byte> entry,
        string hash,
        ILogger logger,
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
            IdempotencyLog.InUse(logger, idempotent.Operation);
            answer = idempotent.KeyInUse(KeyInUse());
            return true;
        }

        try
        {
            if (!idempotent.TryRead(response, json, out answer)) return false;
            IdempotencyLog.Replayed(logger, idempotent.Operation);
            return true;
        }
        catch (Exception exception) when (exception is not NotSupportedException)
        {
            // The case has other members than when the response was stored, or a constructor that doesn't take what it had. A type that isn't in the
            // application's JSON context is a mistake, which stays one.
            answer = default;
            return false;
        }
    }

    private static string UnknownCaller(string operation) =>
        $"{operation} was sent with an idempotency key by a caller that can't be told from others, so the key could be another caller's. Give each authenticated identity of the caller a user ID (a \"{ClaimTypes.NameIdentifier}\" or \"sub\" claim), or register an {nameof(IIdempotencyScope)} that says whose key it is, which code outside an HTTP request needs too. With LaunchPad's authorization package, open the service scope with its caller or a service identity.";

    private static Conflict KeyInUse() => new("The request first sent with this idempotency key is still running; send it again once it is answered.");

    private sealed class OperationScope : IIdempotencyScope
    {
        public IdempotencyCaller GetCaller() => IdempotencyCaller.Anonymous;
    }
}
