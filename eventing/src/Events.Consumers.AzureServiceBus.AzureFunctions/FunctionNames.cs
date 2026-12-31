using System.Security.Cryptography;
using System.Text;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions;

/// <summary>
///     The names of the functions: the topic and the subscription, such as <c>payment_settled_launch_control</c>.
/// </summary>
/// <remarks>
///     A name says what the function receives, and stays when the class of the event host gets another. It is all the worker knows of a function
///     it is asked to run, so it depends on nothing but the subscriptions. The host takes letters, digits, underscores and hyphens, but a
///     function with a hyphen in its name can't be disabled on Linux.
/// </remarks>
internal static class FunctionNames
{
    // What the host allows.
    private const int MaxLength = 128;
    private const int HashLength = 8;

    /// <summary>The name of the function of each subscription. Names that would be the same get a hash of what they stand for.</summary>
    public static IReadOnlyList<(string Name, EventSubscription Subscription)> For(IEnumerable<EventSubscription> subscriptions)
    {
        var readable = subscriptions.Select(subscription => (Name: Readable(subscription), Subscription: subscription)).ToArray();
        var unique = readable.CountBy(one => one.Name, StringComparer.OrdinalIgnoreCase).Where(count => count.Value == 1).Select(count => count.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return [.. readable.Select(one => unique.Contains(one.Name) && one.Name.Length <= MaxLength ? one : (Hashed(one.Name, one.Subscription), one.Subscription))];
    }

    private static string Readable(EventSubscription subscription)
    {
        var name = string.Concat($"{subscription.Topic}_{subscription.Name}".Select(character => char.IsAsciiLetterOrDigit(character) ? character : '_'));
        return char.IsAsciiLetter(name[0]) ? name : $"event_{name}";
    }

    private static string Hashed(string name, EventSubscription subscription)
    {
        // A topic's name has no slash.
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{subscription.Topic}/{subscription.Name}")))[..HashLength];
        return $"{name[..Math.Min(name.Length, MaxLength - HashLength - 1)]}_{hash}";
    }
}
