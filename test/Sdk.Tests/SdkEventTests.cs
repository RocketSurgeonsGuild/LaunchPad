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
