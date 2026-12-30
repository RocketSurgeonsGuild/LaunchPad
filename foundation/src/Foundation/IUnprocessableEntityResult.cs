namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     Makes the <typeparamref name="TResult" /> a validated request answers when its validator rejects it: the result union's
///     <see cref="UnprocessableEntity" /> case. LaunchPad's analyzer writes and registers one for the response of every validated request, and
///     the validation behavior resolves it, so a handler never sees an invalid request.
/// </summary>
/// <typeparam name="TResult">The response of the request, or the item of a stream request: a union with an <see cref="UnprocessableEntity" /> case.</typeparam>
[PublicAPI]
public interface IUnprocessableEntityResult<out TResult>
{
    /// <summary>Makes the result that carries the validation failures.</summary>
    /// <param name="problem">The failures, by the path of the member each is about.</param>
    /// <returns>The result.</returns>
    TResult Create(UnprocessableEntity problem);
}
