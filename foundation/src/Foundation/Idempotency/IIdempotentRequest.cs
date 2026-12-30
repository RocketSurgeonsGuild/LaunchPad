using System.Text.Json;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     What the idempotency behavior needs to know of a request with an <c>[IdempotencyKey]</c> member: its key, and how to store and read
///     back its response. LaunchPad's analyzer writes and registers one for every such request, where the request is declared.
/// </summary>
/// <typeparam name="TRequest">The request.</typeparam>
/// <typeparam name="TResponse">Its response.</typeparam>
[PublicAPI]
public interface IIdempotentRequest<in TRequest, TResponse>
{
    /// <summary>The name of the operation, which the key of each of its requests is stored under.</summary>
    string Operation { get; }

    /// <summary>The key the caller sent, or null when it sent none.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The key.</returns>
    string? GetKey(TRequest request);

    /// <summary>
    ///     A hash of the request's JSON, written through the application's JSON options without the key member: a key sent again with a
    ///     request whose hash differs was reused for a different request.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="options">The application's JSON options, which must have the request's metadata.</param>
    /// <returns>The hash, as base 64.</returns>
    string Hash(TRequest request, JsonSerializerOptions options);

    /// <summary>
    ///     The response to a key sent again with a different request, or to one that is not taken: the response's <c>UnprocessableEntity</c> case, or
    ///     its <c>Problem</c> case.
    /// </summary>
    /// <param name="problem">The problem.</param>
    /// <returns>The response.</returns>
    TResponse KeyReused(UnprocessableEntity problem);

    /// <summary>The response to a key whose first request is still running: the response's <c>Conflict</c> case, or its <c>Problem</c> case.</summary>
    /// <param name="problem">The problem.</param>
    /// <returns>The response.</returns>
    TResponse KeyInUse(Conflict problem);

    /// <summary>Writes the response as JSON, with the metadata of <paramref name="options" />.</summary>
    /// <param name="response">The response.</param>
    /// <param name="options">The application's JSON options.</param>
    /// <returns>
    ///     The entry to store, or null when the response isn't stored: a refusal, a case that answers 401 or 403, which may turn out otherwise
    ///     for the same caller later, or a problem of a kind LaunchPad doesn't know.
    /// </returns>
    byte[]? Write(TResponse response, JsonSerializerOptions options);

    /// <summary>Reads a stored response back; false when the entry is of a case the response no longer has, or one that isn't stored.</summary>
    /// <param name="entry">The stored entry.</param>
    /// <param name="options">The application's JSON options.</param>
    /// <param name="response">The response.</param>
    /// <returns>Whether it was read.</returns>
    bool TryRead(ReadOnlyMemory<byte> entry, JsonSerializerOptions options, [MaybeNullWhen(false)] out TResponse response);
}
