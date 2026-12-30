using Microsoft.Extensions.DependencyInjection;

using Serilog;

namespace Rocket.Surgery.LaunchPad.NodaTime.Joints;

/// <summary>
///     A joint that destructures the NodaTime types in the logger Dovetail creates, the way
///     <see cref="NodaTimeLoggerConfigurationExtensions.NodaTimeTypes" /> does.
///     Implements the <see cref="ISerilogJoint" />
/// </summary>
/// <seealso cref="ISerilogJoint" />
[PublicAPI]
[DovetailExport]
[DovetailCategory(DovetailCategory.Core)]
public sealed class NodaTimeSerilogJoint : ISerilogJoint
{
    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services, LoggerConfiguration loggerConfiguration)
    {
        ArgumentNullException.ThrowIfNull(loggerConfiguration);

        loggerConfiguration.Destructure.NodaTimeTypes();
    }
}
