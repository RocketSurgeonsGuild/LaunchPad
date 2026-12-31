using Joinery.Dovetail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using OpenTelemetry.Exporter;
using Rocket.Surgery.LaunchPad.Hosting.Generated;
using Serilog;

namespace Hosting.Joints.Tests;

/// <summary>
///     The joints that export over OTLP do so only once the configuration says where to. They are live joints, which don't run in a unit test host,
///     so they are called here.
/// </summary>
public class OtlpJointTests
{
    private const string Endpoint = "OTEL_EXPORTER_OTLP_ENDPOINT";

    [Test]
    [Arguments("http://localhost:4318", true)]
    [Arguments(" ", false)]
    [Arguments(null, false)]
    public async Task Should_Export_Traces_And_Metrics_Only_To_A_Configured_Endpoint(string? endpoint, bool exports)
    {
        var context = await JointContext.Create(context => context.Set<IConfiguration>(new AskedConfiguration(endpoint)));

        await ExportsTracesAndMetrics(context).Should().BeEqualTo(exports);
    }

    [Test]
    public async Task Should_Not_Export_Traces_And_Metrics_Without_A_Configuration() =>
        await ExportsTracesAndMetrics(await JointContext.Create()).Should().BeFalse();

    [Test]
    [Arguments("http://localhost:4318", true)]
    [Arguments(" ", false)]
    [Arguments(null, false)]
    public async Task Should_Export_Logs_Only_To_A_Configured_Endpoint(string? endpoint, bool exports)
    {
        var configuration = new AskedConfiguration(endpoint);
        var context = await JointContext.Create(context => context.Set<IConfiguration>(configuration));

        new LaunchPadSerilogOpenTelemetryJoint().Register(context, new ServiceCollection(), new());

        // The sink reads the rest of the standard settings from the application's configuration. The joint itself asks for the endpoint only.
        await configuration.Asked.Contains("OTEL_EXPORTER_OTLP_PROTOCOL").Should().BeEqualTo(exports);
    }

    [Test]
    public async Task Should_Do_Nothing_For_Logs_Without_A_Configuration()
    {
        var logger = new LoggerConfiguration();

        new LaunchPadSerilogOpenTelemetryJoint().Register(await JointContext.Create(), new ServiceCollection(), logger);

        await logger.CreateLogger().Should().NotBeNull();
    }

    private static bool ExportsTracesAndMetrics(IDovetailContext context)
    {
        var services = new ServiceCollection();
        new LaunchPadOtlpExporterJoint().Register(context, services.AddOpenTelemetry());
        return services.Any(service => service.ServiceType.GenericTypeArguments.Contains(typeof(OtlpExporterOptions)));
    }

    // Knows what it was asked for.
    private sealed class AskedConfiguration(string? endpoint) : IConfiguration
    {
        public HashSet<string> Asked { get; } = [];

        public string? this[string key]
        {
            get
            {
                Asked.Add(key);
                return key == Endpoint ? endpoint : null;
            }
            set => throw new NotSupportedException();
        }

        public IEnumerable<IConfigurationSection> GetChildren() => [];
        public IChangeToken GetReloadToken() => throw new NotSupportedException();
        public IConfigurationSection GetSection(string key) => throw new NotSupportedException();
    }
}
