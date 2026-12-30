namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     Says what was delivered in a service scope. The package that delivers a request registers it as a scoped service, opens a scope for each
///     delivery and puts the one request it is about to send in it. How it does that is internal to that package, or anything could claim to be
///     a delivery.
/// </summary>
/// <remarks>
///     The request is compared by reference: one that is only equal, a copy made with <c>with</c>, and the same request in another service
///     scope were not delivered. Without a registration nothing was. Whatever is delivered can be sent more than once in its scope.
/// </remarks>
[PublicAPI]
public interface IDeliveries
{
    /// <summary>
    ///     The request that was delivered in this service scope, or null when there is none.
    /// </summary>
    IDeliveredRequest? Delivered { get; }
}
