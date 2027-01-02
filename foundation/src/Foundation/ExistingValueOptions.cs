using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     Helper methods for creating <see cref="ExistingValueOptionsFactory{TOptions}" /> instances.
/// </summary>
public static class ExistingValueOptions
{
    /// <summary>
    ///     Applys all of the <see cref="IConfigureOptions{TOptions}" />, <see cref="IPostConfigureOptions{TOptions}" />, and <see cref="IValidateOptions{TOptions}" />
    ///     instances to the options instance.
    /// </summary>
    /// <param name="serviceProvider"></param>
    /// <param name="options"></param>
    /// <param name="name"></param>
    /// <typeparam name="TOptions"></typeparam>
    /// <exception cref="OptionsValidationException"></exception>
    public static void Apply<TOptions>(IServiceProvider serviceProvider, TOptions options, string name) where TOptions : class, new() => new ExistingValueOptionsFactory<TOptions>(
        options,
        serviceProvider.GetServices<IConfigureOptions<TOptions>>(),
        serviceProvider.GetServices<IPostConfigureOptions<TOptions>>(),
        serviceProvider.GetServices<IValidateOptions<TOptions>>()
    ).Create(name);
}
