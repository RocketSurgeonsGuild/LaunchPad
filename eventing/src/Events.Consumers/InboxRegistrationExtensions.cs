using System.ComponentModel;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Registers an inbox and what cleans it. A package that keeps inboxes in a database calls it; an application calls that package.
/// </summary>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class InboxRegistrationExtensions
{
    /// <summary>
    ///     Adds an inbox, with an <see cref="IInboxCleaner" /> of its own and the background services that clean and measure every inbox of the
    ///     application, unless <see cref="RemoveInboxBackgroundServices" /> was called.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="inbox">The inbox's name, which no other inbox of the application may have.</param>
    /// <param name="store">Makes the store of the inbox. It is called once.</param>
    /// <returns>Whether the inbox is new; false when the application has it already, and nothing was changed.</returns>
    public static bool TryAddInbox(this IServiceCollection services, string inbox, Func<IServiceProvider, IInboxStore> store)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrEmpty(inbox);
        ArgumentNullException.ThrowIfNull(store);

        if (services.Any(service => !service.IsKeyedService && service.ImplementationInstance is InboxName existing && existing.Name == inbox)) return false;

        services.AddLogging();
        services.TryAddSingleton(TimeProvider.System);
        services.AddOptions<InboxOptions>();
        services.AddSingleton(new InboxName(inbox));
        services.AddKeyedSingleton(inbox, (provider, _) => store(provider));
        services.AddSingleton<IInboxCleaner>(provider => new InboxCleaner(inbox, provider.GetRequiredKeyedService<IInboxStore>(inbox), provider.GetRequiredService<IOptions<InboxOptions>>().Value));
        services.TryAddSingleton<InboxMonitor>();
        services.TryAddSingleton<IInboxMonitor>(static provider => provider.GetRequiredService<InboxMonitor>());
        if (services.Any(service => service.ServiceType == typeof(NoInboxBackgroundServices))) return true;

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, InboxMonitorService>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, InboxBackgroundService>());
        return true;
    }

    /// <summary>
    ///     Leaves the background services that clean and measure the inboxes out of the application, also for an inbox that is added later: for a
    ///     place to run that stops an application while it has nothing to do, such as Azure Functions. Something else has to call
    ///     <see cref="IInboxCleaner.CleanAsync" /> there, or the inboxes grow, and <see cref="IInboxMonitor.MeasureAsync" />, or they have no metrics.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection RemoveInboxBackgroundServices(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // The event hosts of the application can be registered before this or after it.
        services.TryAddSingleton<NoInboxBackgroundServices>();
        foreach (var service in services.Where(static service => !service.IsKeyedService && ( service.ImplementationType == typeof(InboxBackgroundService) || service.ImplementationType == typeof(InboxMonitorService) )).ToArray()) services.Remove(service);
        return services;
    }
}

/// <summary>Says that the application has no background services for its inboxes.</summary>
internal sealed class NoInboxBackgroundServices;

/// <summary>An inbox of the application.</summary>
internal sealed record InboxName(string Name);
