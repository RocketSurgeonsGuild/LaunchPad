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
    ///     Adds an inbox, with an <see cref="IInboxCleaner" /> of its own and the background service that cleans every inbox of the application.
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

        services.AddLaunchPadEvents();
        services.AddOptions<InboxOptions>();
        services.AddOptions<OutboxOptions>();
        services.AddSingleton(new InboxName(inbox));
        services.AddSingleton<IInboxCleaner>(provider => new InboxCleaner(inbox, store(provider), provider.GetRequiredService<IOptions<InboxOptions>>().Value));
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, OutboxBackgroundService>());
        return true;
    }
}

/// <summary>An inbox of the application.</summary>
internal sealed record InboxName(string Name);
