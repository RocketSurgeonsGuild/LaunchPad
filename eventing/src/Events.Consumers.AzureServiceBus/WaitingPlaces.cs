using Azure.Messaging.ServiceBus;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;

/// <summary>
///     The events of one subscription that can wait for their next delivery beside those that are handled.
/// </summary>
/// <param name="count">How many.</param>
/// <param name="locks">Renews their locks.</param>
internal sealed class WaitingPlaces(int count, ServiceBusReceiver locks)
{
    private int _free = count;

    /// <summary>Renews the locks of the events that wait. It receives nothing.</summary>
    public ServiceBusReceiver Locks => locks;

    /// <summary>Takes a place, when there is one.</summary>
    public bool TryTake()
    {
        if (Interlocked.Decrement(ref _free) >= 0) return true;
        Interlocked.Increment(ref _free);
        return false;
    }

    /// <summary>Gives a place back.</summary>
    public void Release() => Interlocked.Increment(ref _free);
}
