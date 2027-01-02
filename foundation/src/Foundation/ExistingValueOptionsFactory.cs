using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     Implementation of <see cref="IOptionsFactory{TOptions}" />.
/// </summary>
/// <typeparam name="TOptions">The type of options being requested.</typeparam>
/// <remarks>
///     Initializes a new instance with the specified options configurations.
/// </remarks>
/// <param name="instance">The instance to configure</param>
/// <param name="setups">The configuration actions to run.</param>
/// <param name="postConfigures">The initialization actions to run.</param>
/// <param name="validations">The validations to run.</param>
public sealed class ExistingValueOptionsFactory<TOptions>
(
    TOptions instance,
    IEnumerable<IConfigureOptions<TOptions>> setups,
    IEnumerable<IPostConfigureOptions<TOptions>> postConfigures,
    IEnumerable<IValidateOptions<TOptions>> validations
) : OptionsFactory<TOptions>(setups, postConfigures, validations)
    where TOptions : class, new()
{
    /// <inheritdoc />
    protected override TOptions CreateInstance(string name) => _instance;

    private readonly TOptions _instance = instance;
}
