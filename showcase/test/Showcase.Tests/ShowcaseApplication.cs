using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;

using Grpc.Net.Client;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using TUnit.Core.Interfaces;

using FactoryClient = Factory.Factory.FactoryClient;

namespace Showcase.Tests;

/// <summary>The showcase, started once for all tests: the AppHost with its containers, and every application in it.</summary>
public sealed class ShowcaseApplication : IAsyncInitializer, IAsyncDisposable
{
    private DistributedApplication? _application;
    private string _token = "";

    private DistributedApplication Application => _application ?? throw new InvalidOperationException("The showcase has not started.");

    /// <summary>Whether the mission archive runs: it needs the Azure Functions host, which CI has.</summary>
    public bool HasArchive { get; private set; }

    public async Task InitializeAsync()
    {
        // The first run on a machine pulls the images and builds the applications.
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(15));
        var builder = await DistributedApplicationTestingBuilder.CreateAsync(typeof(ShowcaseNames), timeout.Token);

        HasArchive = OnPath("func") || Environment.GetEnvironmentVariable("CI") is { Length: > 0 };
        if (!HasArchive) builder.Resources.Remove(builder.Resources.Single(static resource => resource.Name == "archive"));

        // A booster in seconds and a flight in half a minute: the test waits for both.
        Set("factory", "Factory__BoosterBuildTime", "00:00:04");
        Set("factory", "Factory__PayloadBuildTime", "00:00:03");
        Set("factory", "Factory__TransitTime", "00:00:02");
        Set("control-room", "ControlRoom__FlightTime", "00:00:30");

        _application = await builder.BuildAsync(timeout.Token);
        // In the order they start in: one that can't start then fails the tests at once, and doesn't leave the next waiting for it.
        List<string> resources = ["postgres", "cache", "service-bus", "zitadel", "factory", "launch-site", "control-room", "dashboard"];
        if (HasArchive) resources.Add("archive");
        try
        {
            // It returns when all of them have started, which never happens when one fails that another waits for.
            var start = _application.StartAsync(timeout.Token);
            foreach (var resource in resources)
            {
                await _application.ResourceNotifications.WaitForResourceHealthyAsync(resource, WaitBehavior.StopOnResourceUnavailable, timeout.Token);
            }

            await start;
            _token = await SignInAsync(timeout.Token);
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException($"The showcase did not start.{string.Concat(await Task.WhenAll(resources.Select(Describe)))}", exception);
        }

        void Set(string resource, string name, string value) =>
            builder.CreateResourceBuilder((IResourceWithEnvironment)builder.Resources.Single(one => one.Name == resource)).WithEnvironment(name, value);
    }

    /// <summary>A client of a service's HTTP endpoint, signed in as the mission tool's service account.</summary>
    public HttpClient CreateClient(string service)
    {
        var client = Application.CreateHttpClient(service, "http");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        return client;
    }

    /// <summary>The factory's gRPC client, signed in the same way. The factory has HTTPS only, with the developer certificate.</summary>
    public FactoryClient CreateFactoryClient()
    {
        // The certificate is the machine's own, which a build server doesn't trust: this is a test, and the server is on this machine.
        var handler = new SocketsHttpHandler { SslOptions = { RemoteCertificateValidationCallback = static (_, _, _, _) => true } };
        var client = new HttpClient(handler);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        return new(GrpcChannel.ForAddress(Application.GetEndpoint("factory", "https"), new() { HttpClient = client, DisposeHttpClient = true }));
    }

    /// <summary>The end of a resource's log, for a failure to say.</summary>
    public async Task<string> Describe(string resource)
    {
        var state = Application.ResourceNotifications.TryGetCurrentState(resource, out var current) ? $"{current.Snapshot.State?.Text}, {current.Snapshot.HealthStatus}" : "unknown";
        var name = current?.ResourceId ?? resource;
        var lines = new List<string>();
        await foreach (var batch in Application.Services.GetRequiredService<ResourceLoggerService>().GetAllAsync(name)) lines.AddRange(batch.Select(static line => line.Content));
        return $"\n\n{resource}: {state}\n{string.Join('\n', lines.TakeLast(25))}";
    }

    // As the mission tool does (Showcase.MissionTool/ServiceAccount.cs): the client credentials of the service account the AppHost made,
    // which the tool's resource has in its environment.
    private async Task<string> SignInAsync(CancellationToken cancellationToken)
    {
        var tool = (IResourceWithEnvironment)Application.Services.GetRequiredService<DistributedApplicationModel>().Resources.Single(static resource => resource.Name == "mission-tool");
        var configuration = await ExecutionConfigurationBuilder
                                 .Create(tool)
                                 .WithEnvironmentVariablesConfig()
                                 .BuildAsync(Application.Services.GetRequiredService<DistributedApplicationExecutionContext>(), NullLogger.Instance, cancellationToken);
        var settings = configuration.EnvironmentVariables.ToDictionary(static setting => setting.Key, static setting => setting.Value);
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new(settings["Identity__Authority"].TrimEnd('/') + "/"), "oauth/v2/token"))
        {
            Content = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["grant_type"] = "client_credentials",
                    ["scope"] = $"openid urn:zitadel:iam:org:project:id:{settings["Identity__ProjectId"]}:aud urn:zitadel:iam:org:projects:roles",
                }
            ),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes($"{Uri.EscapeDataString(settings["Identity__ClientId"])}:{Uri.EscapeDataString(settings["Identity__ClientSecret"])}"))
        );
        using var handler = new SocketsHttpHandler { SslOptions = { RemoteCertificateValidationCallback = static (_, _, _, _) => true } };
        using var client = new HttpClient(handler);
        using var response = await client.SendAsync(request, cancellationToken);
        var text = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"Zitadel answered {(int)response.StatusCode} to the sign-in: {text}");
        using var answer = JsonDocument.Parse(text);
        return answer.RootElement.GetProperty("access_token").GetString()!;
    }

    private static bool OnPath(string tool) =>
        ( Environment.GetEnvironmentVariable("PATH") ?? "" )
       .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
       .Any(folder => File.Exists(Path.Combine(folder, OperatingSystem.IsWindows() ? tool + ".exe" : tool)));

    public async ValueTask DisposeAsync()
    {
        if (_application is { }) await _application.DisposeAsync();
    }
}

/// <summary>Skips what needs containers on a machine without Docker. CI has it, so there the tests fail without it.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class NeedsDockerAttribute() : SkipAttribute("Docker isn't running")
{
    public override async Task<bool> ShouldSkip(TestRegisteredContext context)
    {
        if (Environment.GetEnvironmentVariable("CI") is { Length: > 0 }) return false;
        try
        {
            // Aspire finds Docker with its command too.
            using var docker = Process.Start(new ProcessStartInfo("docker", "info") { RedirectStandardOutput = true, RedirectStandardError = true })!;
            await Task.WhenAll(docker.StandardOutput.ReadToEndAsync(), docker.StandardError.ReadToEndAsync(), docker.WaitForExitAsync());
            return docker.ExitCode != 0;
        }
        catch (Exception)
        {
            return true;
        }
    }
}
