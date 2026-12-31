using System.ComponentModel;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     Says in the log, when the application starts, that it has requests with an idempotency key and no <see cref="IIdempotencyStore" />, so that a
///     request sent again runs again. LaunchPad registers it in each Keryx host.
/// </summary>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class IdempotencyStoreCheck
{
    /// <summary>Has the application check it when it starts.</summary>
    /// <param name="services">The services, which are read when the application starts, with all it registered by then.</param>
    /// <returns>The services.</returns>
    public static IServiceCollection Register(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.AddSingleton<IHostedService>(provider => new Check(services, provider.GetService<IServiceProviderIsService>(), provider.GetService<ILoggerFactory>()));
    }

    private sealed class Check(IServiceCollection services, IServiceProviderIsService? registered, ILoggerFactory? loggers) : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken)
        {
            // Another container may have a store of its own, which the services don't show.
            if (loggers is null || registered?.IsService(typeof(IIdempotencyStore)) == true || services.Any(static service => !service.IsKeyedService && service.ServiceType == typeof(IIdempotencyStore)))
            {
                return Task.CompletedTask;
            }

            string[] requests = [.. services.Select(static service => Request(service.ServiceType)).OfType<string>().Distinct().Order(StringComparer.Ordinal)];
            if (requests.Length > 0) IdempotencyLog.NoStore(loggers.CreateLogger(typeof(IdempotencyBehavior).FullName!), string.Join(", ", requests));
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        private static string? Request(Type service) =>
            service.IsConstructedGenericType && service.GetGenericTypeDefinition() == typeof(IIdempotentRequest<,>)
                ? service.GenericTypeArguments[0].FullName?.Replace('+', '.')
                : null;
    }
}
