using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Joinery.Dovetail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Rocket.Surgery.LaunchPad.Hosting.Generated;

namespace Hosting.Joints.Tests;

/// <summary>
///     The joints that export over OTLP do so only once the configuration says where to. They are live joints, which don't run in a unit test host,
///     so they are called here.
/// </summary>
public class OtlpJointTests
{
    private const string Endpoint = "OTEL_EXPORTER_OTLP_ENDPOINT";

    [Test]
    public async Task Should_Export_Traces_And_Metrics_To_A_Configured_Endpoint() =>
        await ( await Exported(Configuration("http://localhost:4318")) ).Should().BeEquivalentTo(["http://localhost:4318/v1/metrics", "http://localhost:4318/v1/traces"]);

    [Test]
    [Arguments(" ")]
    [Arguments(null)]
    public async Task Should_Export_No_Traces_And_Metrics_Without_An_Endpoint(string? endpoint) => await ( await Exported(Configuration(endpoint)) ).Should().BeEmpty();

    [Test]
    public async Task Should_Export_No_Traces_And_Metrics_Without_A_Configuration() => await ( await Exported(null) ).Should().BeEmpty();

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
    public async Task Should_Not_Fail_For_Logs_Without_A_Configuration()
    {
        var context = await JointContext.Create();

        await Assert.That(() => new LaunchPadSerilogOpenTelemetryJoint().Register(context, new ServiceCollection(), new())).ThrowsNothing();
    }

    private static IConfiguration Configuration(string? endpoint) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { [Endpoint] = endpoint, ["OTEL_EXPORTER_OTLP_PROTOCOL"] = "http/protobuf" }).Build();

    // Where an application that has a span and a measurement sends them.
    private static async Task<string[]> Exported(IConfiguration? configuration)
    {
        var context = await JointContext.Create(context =>
            {
                if (configuration is { }) context.Set(configuration);
            }
        );
        using var requests = new Requests();
        var services = new ServiceCollection();
        services.AddSingleton(configuration ?? Configuration(null));
        services.ConfigureAll<OtlpExporterOptions>(options => options.HttpClientFactory = () => new(requests, disposeHandler: false));
        var name = $"{nameof(OtlpJointTests)}.{Guid.NewGuid()}";
        new LaunchPadOtlpExporterJoint().Register(context, services.AddOpenTelemetry().WithTracing(tracing => tracing.AddSource(name)).WithMetrics(metrics => metrics.AddMeter(name)));
        await using var provider = services.BuildServiceProvider();
        var traces = provider.GetRequiredService<TracerProvider>();
        var metrics = provider.GetRequiredService<MeterProvider>();
        using var source = new ActivitySource(name);
        using var meter = new Meter(name);

        source.StartActivity("launch")!.Dispose();
        meter.CreateCounter<int>("launches").Add(1);
        traces.ForceFlush();
        metrics.ForceFlush();

        return [.. requests.Sent.Distinct()];
    }

    private sealed class Requests : HttpMessageHandler
    {
        public ConcurrentQueue<string> Sent { get; } = [];

        protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Sent.Enqueue(request.RequestUri!.ToString());
            return new(System.Net.HttpStatusCode.OK);
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(Send(request, cancellationToken));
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
