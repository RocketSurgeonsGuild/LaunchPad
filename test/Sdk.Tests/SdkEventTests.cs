using Sdk.Tests.Scaffolding;

namespace Sdk.Tests;

/// <summary>
///     Events from packed packages, as an application has them: a contracts library declares an event and references Foundation only, and an
///     ASP.NET Core application lists it on an event host and publishes it. The application declares no JSON context and registers nothing:
///     its context comes from the library's manifest, and its event host is registered by the joint Foundation writes into it. A library can
///     have the event host too.
/// </summary>
/// <param name="targetFramework">The target framework of the throwaway projects.</param>
[TargetFrameworks]
public class SdkEventTests(string targetFramework)
{
    private const string Foundation = "Rocket.Surgery.LaunchPad.Foundation";
    private const string ServerSentEvents = "Rocket.Surgery.LaunchPad.ServerSentEvents";
    private const string SignalR = "Rocket.Surgery.LaunchPad.SignalR";
    private const string SignalRClient = "Microsoft.AspNetCore.SignalR.Client";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Send_An_Event_Of_A_Library_To_A_Connected_Client()
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);

        tree.AddProject("contracts", HostModel.None, HostModelShape.Project(HostModel.None, targetFramework).ItemPackageReference(Foundation, packed.Version));
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "contracts", "Program.cs"), Contracts, Cancellation);

        var application = HostModelShape
                         .Project(HostModel.AspNetCore, targetFramework)
                         .ItemProjectReference("../contracts/contracts.csproj")
                         .ItemPackageReference(ServerSentEvents, packed.Version);
        tree.AddProject("app", HostModel.AspNetCore, application);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "app", "Program.cs"), App("Throwaway.Contracts", "LaunchEvents", "/events/launch", Launched, LaunchEvents), Cancellation);

        await tree.Build("app", Cancellation);
        var output = await tree.Run("app", Cancellation);

        await output.Trim().ReplaceLineEndings("\n").Should().BeEqualTo(
            """
            : connected

            event: rocket.launched
            data: {"rocketId":"6f9619ff-8b86-d011-b42d-00cf4fc964ff","window":"primary"}
            id: set
            """
        );
    }

    // The library's own joint registers its event host in the application, which only maps it. Nothing marks the event: the library lists it.
    [Test]
    public async Task Should_Send_An_Event_Over_The_Event_Host_Of_A_Library()
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);

        var library = HostModelShape
                     .Project(HostModel.None, targetFramework)
                     // Dovetail names the class that exports an assembly's joints after its root namespace, which the other projects share.
                     .Property("RootNamespace", "Throwaway.Pads")
                     .ItemInclude("FrameworkReference", "Microsoft.AspNetCore.App")
                     .ItemPackageReference(ServerSentEvents, packed.Version);
        tree.AddProject("pads", HostModel.None, library);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "pads", "Program.cs"), Pads, Cancellation);

        tree.AddProject("app", HostModel.AspNetCore, HostModelShape.Project(HostModel.AspNetCore, targetFramework).ItemProjectReference("../pads/pads.csproj"));
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "app", "Program.cs"), App("Throwaway.Pads", "PadEvents", "/events/pad", "new PadCleaned(\"39A\")"), Cancellation);

        await tree.Build("app", Cancellation);
        var output = await tree.Run("app", Cancellation);

        await output.Trim().ReplaceLineEndings("\n").Should().BeEqualTo(
            """
            : connected

            event: PadCleaned
            data: {"pad":"39A"}
            id: set
            """
        );
    }

    // SignalR's own JSON options have the context the application's build writes, which is all the event is written with.
    [Test]
    public async Task Should_Send_An_Event_Of_A_Library_Over_SignalR()
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);

        tree.AddProject("contracts", HostModel.None, HostModelShape.Project(HostModel.None, targetFramework).ItemPackageReference(Foundation, packed.Version));
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "contracts", "Program.cs"), Contracts, Cancellation);

        var application = HostModelShape
                         .Project(HostModel.AspNetCore, targetFramework)
                         .ItemProjectReference("../contracts/contracts.csproj")
                         .ItemPackageReference(SignalR, packed.Version)
                         .ItemPackageReference(SignalRClient, Repository.PackageVersion(SignalRClient, targetFramework));
        tree.AddProject("app", HostModel.AspNetCore, application);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "app", "Program.cs"), SignalRApp, Cancellation);

        await tree.Build("app", Cancellation);
        var output = await tree.Run("app", Cancellation);

        await output.Trim().ReplaceLineEndings("\n").Should().BeEqualTo(
            """
            {"rocketId":"6f9619ff-8b86-d011-b42d-00cf4fc964ff","window":"primary"}
            id, type, time
            rocket.launched
            """
        );
    }

    // The SDK gives the application OpenTelemetry, and the joints do the rest. The caller's own trace goes through the request, the publish and
    // the push of the event host.
    [Test]
    public async Task Should_Trace_An_Event_From_The_Request_That_Publishes_It()
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);
        tree.AddProject("app", HostModel.AspNetCore, HostModelShape.Project(HostModel.AspNetCore, targetFramework).ItemPackageReference(ServerSentEvents, packed.Version));
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "app", "Program.cs"), TracedApp, Cancellation);

        await tree.Build("app", Cancellation);
        var output = await tree.Run("app", Cancellation);

        await output.Trim().ReplaceLineEndings("\n").Should().BeEqualTo(
            """
            POST /launch: Server, in the caller's trace
              publish PadCleaned: Producer, in the caller's trace
                send PadCleaned: Client, in the caller's trace
            """
        );
    }

    private const string TracedApp = """
        #nullable enable
        using System;
        using System.Collections.Concurrent;
        using System.Diagnostics;
        using System.Linq;
        using System.Net.Http;
        using System.Text.Json.Serialization;
        using System.Threading;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.AspNetCore.Http;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Logging;
        using OpenTelemetry;
        using OpenTelemetry.Trace;
        using Rocket.Surgery.LaunchPad.Events;
        using Throwaway;

        const string Trace = "0af7651916cd43dd8448eb211c80319c";
        var spans = new Collector();
        var builder = WebApplication.CreateBuilder(args);
        builder.Logging.ClearProviders();
        builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJson.Default));
        builder.Services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddProcessor(spans));
        await using var app = await builder.ConfigureDovetail();
        app.Urls.Add("http://127.0.0.1:0");
        app.MapPadEvents();
        app.MapPost("/launch", async (HttpContext context) =>
        {
            await context.RequestServices.GetRequiredService<IEventPublisher>().PublishAsync(new PadCleaned("39A"));
        });
        await app.StartAsync();

        // An invoker adds no trace headers of its own.
        using (var client = new HttpMessageInvoker(new SocketsHttpHandler { ActivityHeadersPropagator = null }))
        using (var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(app.Urls.First()), "/launch")))
        {
            request.Headers.Add("traceparent", $"00-{Trace}-b7ad6b7169203331-01");
            (await client.SendAsync(request, CancellationToken.None)).EnsureSuccessStatusCode();
        }

        await app.StopAsync();
        Print("b7ad6b7169203331", "");

        void Print(string parent, string indent)
        {
            foreach (var span in spans.Ended.Where(z => z.ParentSpanId.ToHexString() == parent))
            {
                Console.WriteLine($"{indent}{span.DisplayName}: {span.Kind}, {(span.TraceId.ToHexString() == Trace ? "in the caller's trace" : "in another trace")}");
                Print(span.SpanId.ToHexString(), indent + "  ");
            }
        }

        internal sealed class Collector : BaseProcessor<Activity>
        {
            public ConcurrentQueue<Activity> Ended { get; } = new();

            public override void OnEnd(Activity data) => Ended.Enqueue(data);
        }

        public record PadCleaned(string Pad);

        [JsonSerializable(typeof(PadCleaned))]
        internal sealed partial class AppJson : JsonSerializerContext;

        [EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true)]
        [Sends<PadCleaned>]
        public static partial class PadEvents;
        """;

    // As App, with a SignalR client.
    private const string SignalRApp = $$"""
        #nullable enable
        using System;
        using System.Linq;
        using System.Text.Json;
        using System.Threading.Tasks;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.AspNetCore.SignalR.Client;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Logging;
        using Rocket.Surgery.LaunchPad.Events;
        using Throwaway;
        using Throwaway.Contracts;

        var builder = WebApplication.CreateBuilder(args);
        builder.Logging.ClearProviders();
        await using var app = await builder.ConfigureDovetail();
        app.Urls.Add("http://127.0.0.1:0");
        app.MapLaunchEvents();
        await app.StartAsync();

        await using (var client = new HubConnectionBuilder().WithUrl(app.Urls.First() + "/events/launch").Build())
        {
            var received = new TaskCompletionSource<(JsonElement Event, JsonElement Attributes)>();
            client.On<JsonElement, JsonElement>("rocket.launched", (@event, attributes) => received.TrySetResult((@event, attributes)));
            await client.StartAsync();
            await using var scope = app.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync({{Launched}});
            var (launched, sent) = await received.Task.WaitAsync(TimeSpan.FromSeconds(30));
            Console.WriteLine(launched.GetRawText());
            // Whether there is a trace depends on what listens.
            Console.WriteLine(string.Join(", ", sent.EnumerateObject().Select(p => p.Name).Where(name => name != "traceparent")));
            Console.WriteLine(sent.GetProperty("type").GetString());
        }

        await app.StopAsync();

        [EventHost(EventTransport.SignalR, AllowAnonymous = true)]
        [Sends<RocketLaunched>]
        public static partial class LaunchEvents;
        """;

    private const string Launched = """new RocketLaunched(Guid.Parse("6f9619ff-8b86-d011-b42d-00cf4fc964ff"), LaunchWindow.Primary)""";

    private const string LaunchEvents = """
        [EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true)]
        [Sends<RocketLaunched>]
        public static partial class LaunchEvents;
        """;

    private const string Pads = """
        using Rocket.Surgery.LaunchPad.Events;

        namespace Throwaway.Pads;

        public record PadCleaned(string Pad);

        [EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true)]
        [Sends<PadCleaned>]
        public static partial class PadEvents;
        """;

    private const string Contracts = """
        using System;
        using Rocket.Surgery.LaunchPad.Events;

        namespace Throwaway.Contracts;

        [Event(Name = "rocket.launched")]
        public record RocketLaunched(Guid RocketId, LaunchWindow Window);

        public enum LaunchWindow { Primary, Backup }
        """;

    // The application connects to itself, publishes one event and prints what the client received, without the event's ID.
    private static string App(string library, string host, string route, string @event, string declaration = "") => $$"""
        #nullable enable
        using System;
        using System.IO;
        using System.Linq;
        using System.Net.Http;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Logging;
        using Rocket.Surgery.LaunchPad.Events;
        using Throwaway;
        using {{library}};

        var builder = WebApplication.CreateBuilder(args);
        builder.Logging.ClearProviders();
        await using var app = await builder.ConfigureDovetail();
        app.Urls.Add("http://127.0.0.1:0");
        app.Map{{host}}();
        await app.StartAsync();

        using (var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()), Timeout = TimeSpan.FromSeconds(30) })
        using (var reader = new StreamReader(await client.GetStreamAsync("{{route}}")))
        {
            await using var scope = app.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync({{@event}});
            while (await reader.ReadLineAsync() is { } line)
            {
                Console.WriteLine(line.StartsWith("id: ") ? "id: set" : line);
                if (line.StartsWith("id: ")) break;
            }
        }

        await app.StopAsync();

        {{declaration}}
        """;
}
