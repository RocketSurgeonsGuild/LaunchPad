using Hosting.Tests.Scaffolding;

using Microsoft.Build.Utilities.ProjectCreation;

using Sdk.Tests.Scaffolding;

namespace Sdk.Tests;

/// <summary>
///     The documents an application's build writes with <c>Microsoft.Extensions.ApiDescription.Server</c>, which runs the application, where
///     there is no broker, no database and no network. Each application reports every connection and every lookup of a host name that anything
///     in its process tries, and what runs of its own. The same application, started as itself, does connect, which shows that the report
///     works and that nothing takes it for its build.
/// </summary>
/// <param name="targetFramework">The target framework of the throwaway projects.</param>
[TargetFrameworks]
public class SdkDocumentBuildTests(string targetFramework)
{
    private const string Topics = "Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus";
    private const string Subscriptions = "Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus";
    private const string DocumentsAtBuild = "Microsoft.Extensions.ApiDescription.Server";
    private const string OpenApi = "Microsoft.AspNetCore.OpenApi";
    private const string Npgsql = "Npgsql.EntityFrameworkCore.PostgreSQL";
    private const string Keryx = "Keryx";
    private const string Connects = "tries to connect";
    private const string Broker = "broker.invalid";
    private const string Database = "database.invalid";
    private const string OwnService = "the application's own service runs";
    private const string AfterHost = "the program goes on";

    // Settings of a developer's machine, which a build has too.
    private static readonly Dictionary<string, string?> _settings = new()
    {
        // A host checks that every service can be made.
        ["DOTNET_ENVIRONMENT"] = "Development",
        ["ServiceBus"] = $"Endpoint=sb://{Broker};SharedAccessKeyName=none;SharedAccessKey=none",
        ["Database"] = $"Host={Database};Database=none",
        ["OTEL_EXPORTER_OTLP_ENDPOINT"] = "http://telemetry.invalid:4317",
    };

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    /// <summary>
    ///     One package makes the build write the document of a worker that sends and receives, without settings and with them. The worker ends
    ///     when its host is built, so nothing of it runs, and the file is what the running worker says, although its program doesn't hand its
    ///     arguments to the host, by which it would learn its name. A library with HTTP hosts brought OpenAPI into it, whose services can't be made
    ///     without endpoints, and it has no reference to <c>Rocket.Surgery.LaunchPad.OpenApi</c>.
    /// </summary>
    [Test]
    public async Task Should_Write_The_Documents_Of_A_Worker_Without_Running_It()
    {
        using var tree = await Tree(HostModel.GenericHost, WorkerProgram, application => application.ItemPackageReference(OpenApi, Repository.PackageVersion(OpenApi, targetFramework)));
        var document = Path.Combine(tree.Directory, "app", "documents", "app_internal.json");

        var first = await Build(tree);
        await first.Should().NotContain(Connects);
        await first.Should().NotContain(OwnService);
        await first.Should().NotContain(AfterHost);
        await Directory.GetFiles(Path.GetDirectoryName(document)!).Should().BeEquivalentTo([document]);
        var written = await File.ReadAllTextAsync(document, Cancellation);
        await written.Should().Contain("\"title\": \"app | internal\"");
        await written.Should().Contain("\"PadBuilt\"");
        await written.Should().Contain("\"subscription\": \"pad-crew\"");

        var time = File.GetLastWriteTimeUtc(document);
        await ( await Build(tree) ).Should().NotContain("Writing document");
        await File.GetLastWriteTimeUtc(document).Should().BeEqualTo(time);

        // The next build writes it again, though nothing changed.
        File.Delete(Directory.GetFiles(Path.Combine(tree.Directory, "app", "obj"), "*.OpenApiFiles.cache").Single());
        var configured = await Build(tree, _settings);
        await configured.Should().Contain("Writing document");
        await configured.Should().NotContain(Connects);
        await configured.Should().NotContain(OwnService);
        await configured.Should().NotContain(AfterHost);
        await ( await File.ReadAllTextAsync(document, Cancellation) ).Should().BeEqualTo(written);

        var served = Path.Combine(tree.Directory, "served.json");
        await tree.Run("app", Cancellation, $"\"{served}\"");
        await Convert.ToHexString(await File.ReadAllBytesAsync(served, Cancellation)).Should().BeEqualTo(Convert.ToHexString(await File.ReadAllBytesAsync(document, Cancellation)));

        await RunningConnects(tree);
    }

    /// <summary>
    ///     A web application has to start for its documents, and so do its own hosted services. LaunchPad's receiver, outbox and creator of
    ///     topics and subscriptions stay as they are.
    /// </summary>
    [Test]
    public async Task Should_Not_Connect_While_The_Build_Writes_The_Documents_Of_A_Web_Application()
    {
        using var tree = await Tree(HostModel.AspNetCore, WebProgram);

        var output = await Build(tree, _settings);

        await output.Should().NotContain(Connects);
        await output.Should().Contain(OwnService);
        await Directory.GetFiles(Path.Combine(tree.Directory, "app", "documents")).Select(Path.GetFileName).Should().BeEquivalentTo(["app.json", "app_internal.json"]);
        await RunningConnects(tree);
    }

    /// <summary>
    ///     A web application may build a host of its own besides, for a migration say. It is not the one whose documents the build writes, so
    ///     the program goes on, and the endpoints it maps after are in the document.
    /// </summary>
    [Test]
    public async Task Should_Write_The_Documents_Of_A_Web_Application_That_Builds_A_Second_Host()
    {
        using var tree = await Tree(
            HostModel.AspNetCore,
            SecondHostProgram,
            static project => project.ItemInclude(
                "DovetailHost",
                "HostApplication",
                metadata: new Dictionary<string, string?>
                {
                    ["HostBuilderType"] = "global::Microsoft.Extensions.Hosting.HostApplicationBuilder",
                    ["HostBuilderName"] = "builder",
                    ["HostType"] = "global::Microsoft.Extensions.Hosting.IHost",
                    ["HelperName"] = "global::Joinery.Dovetail.DovetailHostApplicationHelpers",
                }
            )
        );

        // Not in development: a host that is no web application can't make MVC's services, which every host of a web project gets.
        var output = await Build(tree, new Dictionary<string, string?>(_settings) { ["DOTNET_ENVIRONMENT"] = "Production" });

        await output.Should().NotContain(Connects);
        await output.Should().Contain(AfterHost);
        var documents = Path.Combine(tree.Directory, "app", "documents");
        await ( await File.ReadAllTextAsync(Path.Combine(documents, "app.json"), Cancellation) ).Should().Contain("/after");
        await ( await File.ReadAllTextAsync(Path.Combine(documents, "app_internal.json"), Cancellation) ).Should().Contain("\"PadBuilt\"");
    }

    /// <summary>
    ///     A worker that applies no joints starts, as a web application does, and nothing of LaunchPad's connects then either.
    /// </summary>
    [Test]
    public async Task Should_Not_Connect_While_The_Build_Writes_The_Documents_Of_A_Worker_Without_Joints()
    {
        using var tree = await Tree(HostModel.GenericHost, WithoutJointsProgram);

        var output = await Build(tree, _settings);

        await output.Should().NotContain(Connects);
        await output.Should().Contain(OwnService);
        await Directory.GetFiles(Path.Combine(tree.Directory, "app", "documents")).Select(Path.GetFileName).Should().BeEquivalentTo(["app_internal.json"]);
        await RunningConnects(tree);
    }

    // As it runs anywhere, with what the build's tool passes to an application. The creator of topics goes first, and the host doesn't start
    // without its topics, so the receiver and the outbox have a run of their own.
    private static async Task RunningConnects(SdkTree tree)
    {
        await Runs("true", Broker);
        await Runs("false", Broker, Database);

        async Task Runs(string createTopics, params string[] hosts)
        {
            var application = Path.Combine(tree.Directory, "app", "bin", "Debug", tree.TargetFramework, "app.dll");
            var settings = new Dictionary<string, string?>(_settings) { ["CreateTopics"] = createTopics, ["Expected"] = string.Join(' ', hosts) };
            var output = await DotnetCli.Run($"\"{application}\" --applicationName=app", tree.Directory, settings, Cancellation);
            foreach (var host in hosts) await output.Should().Contain($"{Connects} to {host}");
        }
    }

    private static Task<string> Build(SdkTree tree, IReadOnlyDictionary<string, string?>? environment = null) =>
        DotnetCli.Run($"build \"{Path.Combine(tree.Directory, "app", "app.csproj")}\" --nologo -nodeReuse:false", tree.Directory, environment, Cancellation);

    private async Task<SdkTree> Tree(HostModel host, string program, Action<ProjectCreator>? configure = null)
    {
        var packed = await PackedSdk.Pack();
        var tree = new SdkTree(packed, targetFramework);
        var application = HostModelShape
                         .Project(host, targetFramework)
                         .Property("ImplicitUsings", "enable")
                         .Property("OpenApiDocumentsDirectory", "documents")
                         .ItemPackageReference(Topics, packed.Version)
                         .ItemPackageReference(Subscriptions, packed.Version)
                         .ItemPackageReference(Npgsql, Repository.PackageVersion(Npgsql, targetFramework))
                         .ItemPackageReference(Keryx, Repository.PackageVersion(Keryx, targetFramework))
                         .ItemPackageReference(DocumentsAtBuild, Repository.PackageVersion(DocumentsAtBuild, targetFramework));
        configure?.Invoke(application);
        tree.AddProject("app", host, application);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "app", "Program.cs"), program, Cancellation);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "app", "Events.cs"), Events, Cancellation);
        return tree;
    }

    private const string WorkerProgram = $$"""
        using Bielu.AspNetCore.AsyncApi.Services;
        using ByteBard.AsyncAPI;
        using ByteBard.AsyncAPI.Models;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Hosting;
        using Throwaway;

        using var connections = new Connections();
        var builder = Host.CreateApplicationBuilder();
        builder.Services.AddPads(builder.Configuration);
        // What the joint of a library's OpenAPI documents does.
        builder.Services.AddOpenApi("internal");
        using var host = await builder.ConfigureDovetail();
        Console.WriteLine("{{AfterHost}}");
        if (args is [var path] && path.EndsWith(".json"))
        {
            var document = await host.Services.GetRequiredKeyedService<IAsyncApiDocumentProvider>("internal").GetAsyncApiDocumentAsync(CancellationToken.None);
            await File.WriteAllTextAsync(path, document.SerializeAsJson(AsyncApiVersion.AsyncApi3_0));
            return;
        }

        await connections.Run(host);
        """;

    private const string WebProgram = """
        using Microsoft.AspNetCore.Builder;
        using Microsoft.AspNetCore.Hosting;
        using Throwaway;

        using var connections = new Connections();
        var builder = WebApplication.CreateBuilder(args);
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddPads(builder.Configuration);
        await using var app = await builder.ConfigureDovetail();
        await connections.Run(app);
        """;

    private const string SecondHostProgram = $$"""
        using Microsoft.AspNetCore.Builder;
        using Microsoft.AspNetCore.Hosting;
        using Microsoft.Extensions.Hosting;
        using Throwaway;

        using var connections = new Connections();
        var builder = WebApplication.CreateBuilder(args);
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddPads(builder.Configuration);
        await using var app = await builder.ConfigureDovetail();
        var second = Host.CreateApplicationBuilder();
        second.Services.AddPads(second.Configuration);
        using (await second.ConfigureDovetail()) Console.WriteLine("{{AfterHost}}");
        app.MapGet("/after", () => "after");
        await connections.Run(app);
        """;

    private const string WithoutJointsProgram = """
        using System.Text.Json;
        using Keryx;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Hosting;
        using Rocket.Surgery.LaunchPad.Events.AsyncApi;
        using Throwaway;

        using var connections = new Connections();
        var builder = Host.CreateApplicationBuilder(args);
        // What the joints do for an application that receives.
        builder.Services.AddKeryx().Configure<JsonSerializerOptions>(static options => options.TypeInfoResolverChain.Add(AppJson.Default));
        builder.Services.AddPads(builder.Configuration).AddPadEvents().AddPadReceipts().AddLaunchPadAsyncApi();
        using var host = builder.Build();
        await connections.Run(host);
        """;

    private const string Events = $$"""
        #nullable enable
        using System.Diagnostics.Tracing;
        using System.Text.Json.Serialization;
        using Microsoft.EntityFrameworkCore;
        using Microsoft.Extensions.Configuration;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Hosting;
        using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
        using Rocket.Surgery.LaunchPad.Events;
        using Rocket.Surgery.LaunchPad.Foundation;

        namespace Throwaway;

        public record PadBuilt(string Pad);

        public record PadCleaned(string Pad);

        [JsonSerializable(typeof(PadBuilt))]
        [JsonSerializable(typeof(PadCleaned))]
        internal sealed partial class AppJson : JsonSerializerContext;

        [EventHost(EventTransport.AzureServiceBus)]
        [Sends<PadBuilt>]
        public static partial class PadEvents;

        [EventHost(EventTransport.AzureServiceBus, Subscription = "pad-crew")]
        [Receives<PadCleaned>]
        public static partial class PadReceipts;

        public static partial class OnPadCleaned
        {
            public sealed record Message(PadCleaned Event) : Received<PadCleaned>(Event);

            private static ValueTask<Outcome> Handle(Message message) => new(new Done());
        }

        public sealed class PadContext(DbContextOptions<PadContext> options) : DbContext(options);

        internal sealed class OwnService : BackgroundService
        {
            protected override Task ExecuteAsync(CancellationToken stoppingToken)
            {
                Console.WriteLine("{{OwnService}}");
                return Task.CompletedTask;
            }
        }

        internal static class Pads
        {
            public static IServiceCollection AddPads(this IServiceCollection services, IConfiguration configuration) =>
                services
                   .AddJsonTypeInfoResolver(AppJson.Default)
                   .AddDbContext<PadContext>(options => options.UseNpgsql(configuration["Database"]))
                   .Configure<AzureServiceBusOptions>(
                        options =>
                        {
                            options.ConnectionString = configuration["ServiceBus"];
                            options.CreateTopics = configuration["CreateTopics"] != "false";
                        }
                    )
                   .AddHostedService<OwnService>();
        }

        /// <summary>Reports what .NET itself says about the sockets of the process.</summary>
        internal sealed class Connections : EventListener
        {
            private readonly TaskCompletionSource _tried = new(TaskCreationOptions.RunContinuationsAsynchronously);

            // Set before the events begin, which is in the constructor of the base class.
            private readonly HashSet<string> _expected = [.. (Environment.GetEnvironmentVariable("Expected") ?? "").Split(' ')];

            /// <summary>Runs the host until everything expected has tried to connect, or for half a minute.</summary>
            public async Task Run(IHost host)
            {
                // The host doesn't start without its database and its broker.
                var run = host.RunAsync();
                await Task.WhenAny(_tried.Task, run, Task.Delay(TimeSpan.FromSeconds(30)));
                // The build's tool ends the process.
                if (DocumentBuild.IsRunning) await run;
                Console.Out.Flush();
                Environment.Exit(0);
            }

            protected override void OnEventSourceCreated(EventSource source)
            {
                if (source.Name is "System.Net.Sockets" or "System.Net.NameResolution") EnableEvents(source, EventLevel.Informational);
            }

            protected override void OnEventWritten(EventWrittenEventArgs written)
            {
                if (written.EventName is not ("ConnectStart" or "ResolutionStart")) return;
                Console.WriteLine($"{{Connects}} to {written.Payload?[0]}");
                lock (_expected)
                {
                    if (_expected.Remove($"{written.Payload?[0]}") && _expected.Count == 0) _tried.TrySetResult();
                }
            }
        }
        """;
}
