namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     Marks a mediator request that only LaunchPad itself delivers, such as an event the application receives from a broker. Nobody asked for
///     it, so it states no access rule. With <c>Rocket.Surgery.LaunchPad.Authorization</c> it runs only where <see cref="IDeliveries" /> says
///     that this very object was delivered in the service scope it is sent in, and is refused when anything else sends it.
/// </summary>
[PublicAPI]
public interface IDeliveredRequest;
