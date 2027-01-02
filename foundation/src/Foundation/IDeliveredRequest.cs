namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     Marks a mediator request that LaunchPad itself delivers, such as an event the application receives from a broker. Nobody asked for
///     it, so it states no access rule, and <c>Rocket.Surgery.LaunchPad.Authorization</c> asks none of it: its handler runs as the service
///     identity the request names, or as nobody. Nothing checks who sends one, so an application never makes one of what a caller sent.
/// </summary>
[PublicAPI]
public interface IDeliveredRequest;
