using System.ComponentModel;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Registers what validates the events an application receives.
/// </summary>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class ReceivedEventServiceCollectionExtensions
{
    /// <summary>
    ///     Registers the validator of a received request, which validates its event, and what rejects an invalid one. The <c>Add{Host}</c>
    ///     LaunchPad's analyzer writes for an event host calls it for each event the host receives. Adding one again changes nothing.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <typeparam name="TEvent">The event's type.</typeparam>
    /// <typeparam name="TRequest">The type the application derives from <see cref="Received{TEvent}" />.</typeparam>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddReceivedEvent<TEvent, TRequest>(this IServiceCollection services)
        where TEvent : notnull
        where TRequest : Received<TEvent>
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions();
        services.TryAddSingleton<IUnprocessableEntityResult<Outcome>, ReceivedEventRejection>();
        if (!services.Any(service => !service.IsKeyedService && service.ImplementationType == typeof(ReceivedEventValidator<TRequest, TEvent>)))
        {
            services.AddScoped<IValidator<TRequest>, ReceivedEventValidator<TRequest, TEvent>>();
        }

        return services;
    }
}
