using System.Runtime.CompilerServices;

using Keryx;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     Refuses a request whose access rules its caller doesn't meet, in every pipeline of every application that has this package, before any
///     other behavior runs (<c>docs/adr/0022-a-request-states-who-may-send-it.md</c>).
/// </summary>
/// <remarks>
///     <para>
///         A refused request is answered with the <see cref="Unauthorized" /> or <see cref="Forbidden" /> case of its response. A request with
///         no response, a stream, and a response without an <see cref="IAuthorizationRefusal{TResponse}" /> throw
///         <see cref="NotAuthenticatedException" /> or <see cref="NotAuthorizedException" />, a stream when its first item is asked for.
///     </para>
///     <para>
///         The methods have no constraints but Keryx's own. Keryx leaves a behavior out of the pipeline of a request that doesn't fit its
///         constraints, without a word, and the request would run unchecked.
///     </para>
/// </remarks>
[PublicAPI]
[RequestBehavior]
[StreamBehavior]
[GlobalBehavior]
[BehaviorOrder(Phase.Outermost, Order = int.MinValue)]
public static class AuthorizationCheck
{
    /// <summary>
    ///     Checks a request with a response.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="next">The rest of the pipeline.</param>
    /// <param name="guard">Decides about the request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <param name="refusal">Makes the response of a refusal.</param>
    /// <typeparam name="TRequest">The request's type.</typeparam>
    /// <typeparam name="TResponse">The response's type.</typeparam>
    /// <typeparam name="TNext">The rest of the pipeline.</typeparam>
    /// <returns>The response.</returns>
    public static async ValueTask<TResponse> Handle<TRequest, TResponse, TNext>(
        TRequest request,
        TNext next,
        AccessGuard guard,
        CancellationToken cancellationToken,
        IAuthorizationRefusal<TResponse>? refusal = null
    )
        where TRequest : IRequest<TResponse>
        where TNext : struct, INext<TResponse>
    {
        ArgumentNullException.ThrowIfNull(guard);
        if (AuthorizationSelfTest.Answers(request)) return default!;
        HandedOnCaller.RequireFlow();
        var decision = await guard.CheckAsync(request, cancellationToken).ConfigureAwait(false);
        if (decision.Answer != AccessAnswer.Allowed)
        {
            return refusal is null ? throw Refusals.Exception(decision.Answer)
                : decision.Answer == AccessAnswer.NotSignedIn ? refusal.Create(new Unauthorized(Refusals.NotSignedIn))
                : refusal.Create(new Forbidden(Refusals.NotAllowed));
        }

        HandedOnCaller.Set(decision.Caller);
        return await next.InvokeAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    ///     Checks a request with no response.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="next">The rest of the pipeline.</param>
    /// <param name="guard">Decides about the request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <typeparam name="TRequest">The request's type.</typeparam>
    /// <typeparam name="TNext">The rest of the pipeline.</typeparam>
    /// <returns>A task that completes when the request was handled.</returns>
    public static async ValueTask Handle<TRequest, TNext>(TRequest request, TNext next, AccessGuard guard, CancellationToken cancellationToken)
        where TRequest : IRequest
        where TNext : struct, INext
    {
        ArgumentNullException.ThrowIfNull(guard);
        if (AuthorizationSelfTest.Answers(request)) return;
        HandedOnCaller.RequireFlow();
        var decision = await guard.CheckAsync(request, cancellationToken).ConfigureAwait(false);
        if (decision.Answer != AccessAnswer.Allowed) throw Refusals.Exception(decision.Answer);

        HandedOnCaller.Set(decision.Caller);
        await next.InvokeAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    ///     Checks a stream request when its first item is asked for.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="next">The rest of the pipeline.</param>
    /// <param name="guard">Decides about the request.</param>
    /// <param name="cancellationToken">Cancels the stream.</param>
    /// <typeparam name="TRequest">The request's type.</typeparam>
    /// <typeparam name="TItem">The type of its items.</typeparam>
    /// <typeparam name="TNext">The rest of the pipeline.</typeparam>
    /// <returns>The items.</returns>
    public static async IAsyncEnumerable<TItem> HandleAsync<TRequest, TItem, TNext>(
        TRequest request,
        TNext next,
        AccessGuard guard,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
        where TRequest : IStreamRequest<TItem>
        where TNext : struct, IStreamNext<TItem>
    {
        ArgumentNullException.ThrowIfNull(guard);
        if (AuthorizationSelfTest.Answers(request)) yield break;

        // Nothing is handed on: a stream has no idempotency key, and a request its handler sends is checked itself.
        var decision = await guard.CheckAsync(request, cancellationToken).ConfigureAwait(false);
        if (decision.Answer != AccessAnswer.Allowed) throw Refusals.Exception(decision.Answer);

        await foreach (var item in next.InvokeAsync(cancellationToken).ConfigureAwait(false)) yield return item;
    }
}
