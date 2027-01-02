using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>Registers the <see cref="IIdempotencyScope" /> of a package.</summary>
[PublicAPI]
public static class IdempotencyScopeServiceCollectionExtensions
{
    /// <summary>
    ///     Registers a scope unless another one is registered, as a singleton. The scope that names no caller, which Foundation registers for an
    ///     application that has none, doesn't count as one: whichever of the two is registered first, this one stays.
    /// </summary>
    /// <param name="services">The services.</param>
    /// <typeparam name="TScope">The scope.</typeparam>
    /// <returns>The services.</returns>
    public static IServiceCollection TryAddIdempotencyScope<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TScope>(this IServiceCollection services) where TScope : class, IIdempotencyScope
    {
        ArgumentNullException.ThrowIfNull(services);
        for (var index = services.Count - 1; index >= 0; index--)
        {
            if (services[index] is { IsKeyedService: false, ImplementationInstance: { } instance } && ReferenceEquals(instance, IdempotencyBehavior.NoScope)) services.RemoveAt(index);
        }

        services.TryAddSingleton<IIdempotencyScope, TScope>();
        return services;
    }
}
