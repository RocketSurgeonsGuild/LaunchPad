using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     The request of the delivery whose service scope this is. Only this package sets it: whatever else could, could claim to be the broker.
/// </summary>
internal sealed class Deliveries : IDeliveries
{
    public IDeliveredRequest? Delivered { get; set; }
}
