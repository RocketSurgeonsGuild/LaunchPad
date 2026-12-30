using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Rocket.Surgery.LaunchPad.Analyzers.Events;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents;
using Rocket.Surgery.LaunchPad.Events.Producers.SignalR;

namespace Api.Generators.Tests;

/// <summary>
///     An event host lists the events it sends one by one, and gets the method that registers what pushes each of them and the one that maps its
///     endpoint, or its hub over SignalR. Where Foundation's <c>LaunchPadEventHostsJoint</c> template is, the generator writes what registers every
///     host of the assembly.
/// </summary>
public class EventHostGeneratorTests() : EventHostTest()
{
    // The names, documents and authorization of a host: a policy each, roles and schemes together, nobody in particular, and everybody.
    private const string Hosts = Usings + """
        namespace Sample.Host
        {
            [EventHost(EventTransport.ServerSentEvents, Policy = ["launch-control", "badge"])]
            [Sends<RocketLaunched>(Audience = ApiAudience.Public, Version = "2")]
            [Sends<Rockets.Retired>]
            [Sends<CountdownHeld>(Audience = ApiAudience.Private)]
            [Sends<Outcome>]
            [Sends<Changed<RocketLaunched>>]
            public static partial class LaunchEvents;

            [EventHost(EventTransport.ServerSentEvents, Group = "crew", RoutePrefix = "", Roles = ["director", "engineer"], AuthenticationSchemes = ["Bearer"])]
            [Sends<RocketLaunched>(Audience = ApiAudience.Private)]
            internal static partial class CrewUpdates;

            [EventHost(EventTransport.ServerSentEvents)]
            [Sends<CountdownHeld>(Version = "v2.1-beta")]
            public static partial class PadUpdates;

            [EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true, RoutePrefix = "live/v1")]
            [Sends<CountdownHeld>]
            public static partial class Events;
        }
        """;

    [Test]
    public async Task Should_Write_The_Methods_Of_Each_Host()
    {
        var result = await ( await EventServer() ).AddSources(Hosts, Joint).Build().GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Verify(result);
    }

    // As the hosts above, over SignalR, and one over server-sent events beside them.
    private const string Hubs = Usings + """
        namespace Sample.Host
        {
            [EventHost(EventTransport.SignalR, Policy = ["launch-control", "badge"])]
            [Sends<RocketLaunched>(Audience = ApiAudience.Public, Version = "2")]
            [Sends<Rockets.Retired>]
            [Sends<CountdownHeld>(Audience = ApiAudience.Private)]
            [Sends<Outcome>]
            [Sends<Changed<RocketLaunched>>]
            public static partial class LaunchEvents;

            [EventHost(EventTransport.SignalR, Group = "crew", RoutePrefix = "", Roles = ["director", "engineer"], AuthenticationSchemes = ["Bearer"])]
            [Sends<RocketLaunched>(Audience = ApiAudience.Private)]
            internal static partial class CrewUpdates;

            [EventHost(EventTransport.SignalR, AllowAnonymous = true, RoutePrefix = "live/v1")]
            [Sends<CountdownHeld>]
            public static partial class Events
            {
                static partial void ConfigureConnections(Microsoft.AspNetCore.Http.Connections.HttpConnectionDispatcherOptions options) => options.AllowStatefulReconnects = true;
            }

            [EventHost(EventTransport.ServerSentEvents)]
            [Sends<CountdownHeld>]
            public static partial class PadUpdates;
        }
        """;

    [Test]
    public async Task Should_Write_The_Hub_Of_Each_SignalR_Host()
    {
        var result = await ( await EventServer() ).AddSources(Hubs, Joint).Build().GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Verify(result);
    }

    // An operation can have every one of these: Asp.Versioning's parser reads them.
    [Test]
    [Arguments("2", "v2")]
    [Arguments("2.0", "v2")]
    [Arguments("2.1-beta.1", "v2.1-beta.1")]
    [Arguments("2024-12-01", "v2024-12-01")]
    [Arguments("2024-12-01-preview", "v2024-12-01-preview")]
    [Arguments("2024-12-01.2.1-rc.1", "v2024-12-01.2.1-rc.1")]
    public async Task Should_Name_The_Document_Of_Every_Version_An_Operation_Can_Have(string version, string expected)
    {
        await Asp.Versioning.ApiVersionParser.Default.TryParse(version, out _).Should().BeTrue();

        var result = await ( await EventServer() )
                          .AddSources(Usings + $"[EventHost(EventTransport.ServerSentEvents)] [Sends<RocketLaunched>(Version = \"{version}\")] public static partial class LaunchEvents;")
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Source(result.FinalCompilation, "LaunchEvents.ServerSentEvents.g.cs")!.Should().Contain($"DocumentName = \"internal-{expected}\"");
    }

    // Legal names that have each kept the generator from writing a host, or every host, or would.
    [Test]
    [Arguments("ServerSentEvents", "Host", "public static partial class @event;", "Mapevent")]
    [Arguments("ServerSentEvents", "@event", "public static partial class PadEvents;", "MapPadEvents")]
    [Arguments("ServerSentEvents", "Host", "public static partial class launchEvents;", "MaplaunchEvents")]
    [Arguments("ServerSentEvents", "Host", "public static partial class Clients;", "MapClients")]
    [Arguments("ServerSentEvents", "Host", "public static partial class PadEvents { public static int Clients => 1; }", "MapPadEvents")]
    [Arguments("SignalR", "Host", "public static partial class @event;", "Mapevent")]
    [Arguments("SignalR", "SignalR", "public static partial class PadEvents;", "MapPadEvents")]
    [Arguments("SignalR", "Host", "public static partial class Hub;", "MapHub")]
    [Arguments("SignalR", "Host", "public static partial class SignalREventHost;", "MapSignalREventHost")]
    [Arguments("SignalR", "Host", "public static partial class PadEvents { public static int Hub => 1; }", "MapPadEvents")]
    public async Task Should_Write_A_Host_Whatever_Its_Name(string transport, string @namespace, string host, string method)
    {
        var result = await ( await EventServer() ).AddSources(
                                                       Usings + $$"""
                                                       namespace Sample.{{@namespace}}
                                                       {
                                                           [EventHost(EventTransport.{{transport}}, Group = "other")]
                                                           [Sends<CountdownHeld>]
                                                           {{host}}

                                                           [EventHost(EventTransport.{{transport}})]
                                                           [Sends<RocketLaunched>]
                                                           public static partial class LaunchEvents;

                                                           public static class Endpoints
                                                           {
                                                               public static void Map(Microsoft.AspNetCore.Routing.IEndpointRouteBuilder endpoints)
                                                               {
                                                                   endpoints.{{method}}();
                                                                   endpoints.MapLaunchEvents();
                                                               }
                                                           }
                                                       }
                                                       """,
                                                       Joint
                                                   )
                                                  .Build()
                                                  .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
    }

    [Test]
    [Arguments("ServerSentEvents")]
    [Arguments("SignalR")]
    public async Task Should_Allow_An_Obsolete_Event(string transport)
    {
        var result = await ( await EventServer() ).AddSources(
                                                       Usings + $"""
                                                       #pragma warning disable CS0618
                                                       [EventHost(EventTransport.{transport})]
                                                       [Sends<Liftoff>]
                                                       public static partial class LaunchEvents;
                                                       """
                                                   )
                                                  .Build()
                                                  .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await result.FinalDiagnostics.Where(d => d.Id is "CS0612" or "CS0618").Should().BeEmpty();
        await Source(result.FinalCompilation, $"LaunchEvents.{transport}.g.cs")!.Should().Contain("#pragma warning disable CS1591, CS0612, CS0618");
    }

    // What the AsyncAPI documents say: the documentation of the host and its events, a message and dates with quotes in them, and the dates
    // that count (LPAD1052 and LPAD1053 report the others).
    [Test]
    public async Task Should_Describe_A_Host_And_Its_Events()
    {
        var result = await ( await EventServer() ).AddSources(
                                                       Usings + """
                                                       #pragma warning disable CS0612, CS0618
                                                       /// <summary>Tells <see cref="RocketLaunched" /> and "the rest".</summary>
                                                       [EventHost(EventTransport.ServerSentEvents)]
                                                       [Sends<Documented>]
                                                       [Sends<Dated>]
                                                       [Sends<Undated>]
                                                       [Sends<NotObsolete>]
                                                       [Sends<Wrong>]
                                                       [Sends<Old.Nested>]
                                                       public static partial class LaunchEvents;

                                                       /// <summary>An event with a summary.</summary>
                                                       public record Documented(string Pad);

                                                       [System.Obsolete("Use \"RocketLaunched\"."), Rocket.Surgery.LaunchPad.Foundation.Deprecated("2026-01-31", Sunset = "2026-12-31", Link = "https://example.com/liftoff")]
                                                       public record Dated(string Pad);

                                                       [System.Obsolete]
                                                       public record Undated(string Pad);

                                                       [Rocket.Surgery.LaunchPad.Foundation.Deprecated("2026-01-31")]
                                                       public record NotObsolete(string Pad);

                                                       [System.Obsolete("Dates that are not valid."), Rocket.Surgery.LaunchPad.Foundation.Deprecated("31-01-2026")]
                                                       public record Wrong(string Pad);

                                                       [System.Obsolete("The type it is nested in.")]
                                                       public static class Old { public record Nested(string Pad); }
                                                       """
                                                   )
                                                  .Build()
                                                  .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Verify(result);
    }

    // Every project with Foundation has the joint, so it has to have the method the joint calls.
    [Test]
    public async Task Should_Write_An_Empty_Registration_Without_Hosts()
    {
        var result = await ( await EventServer() ).AddSources(Joint).Build().GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Source(result.FinalCompilation, "LaunchPadEventHosts.g.cs").Should().NotBeNull();
    }

    [Test]
    public async Task Should_Write_No_Registration_Without_The_Joint()
    {
        var result = await ( await EventServer() ).AddSources(Hosts).Build().GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Source(result.FinalCompilation, "LaunchPadEventHosts.g.cs").Should().BeNull();
    }

    [Test]
    public async Task Should_Not_Write_Again_When_An_Unrelated_File_Changes()
    {
        var (driver, compilation) = await Run();

        driver = driver.RunGenerators(compilation.AddSyntaxTrees(Parse("public static class Unrelated { public const int Value = 1; }")), TestContext.CancellationToken);

        foreach (var step in new[] { "EventHosts", "ServerSentEventHosts", "SignalRHosts", "EventHostRegistrations" })
        {
            await Reasons(driver, step).Should().NotBeEmpty();
            await Reasons(driver, step).Should().All(reason => reason is IncrementalStepRunReason.Unchanged or IncrementalStepRunReason.Cached);
        }
    }

    [Test]
    public async Task Should_Write_Again_When_A_Listed_Event_Changes_In_Another_File()
    {
        var (driver, compilation) = await Run();
        var events = compilation.SyntaxTrees.Single(t => t.ToString().Contains("countdown.held", StringComparison.Ordinal));
        var edited = compilation.ReplaceSyntaxTree(events, Parse(Events.Replace("countdown.held", "countdown.paused", StringComparison.Ordinal)));

        driver = driver.RunGenerators(edited, TestContext.CancellationToken);

        await Reasons(driver, "EventHosts").Should().Contain(IncrementalStepRunReason.Modified);
        await driver.GetRunResult().GeneratedTrees.Any(t => t.ToString().Contains("\"countdown.paused\"", StringComparison.Ordinal)).Should().BeTrue();
    }

    private static string? Source(Compilation compilation, string file) => compilation.SyntaxTrees.SingleOrDefault(t => t.FilePath.EndsWith(file, StringComparison.Ordinal))?.ToString();

    private static SyntaxTree Parse(string source) =>
        CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview, preprocessorSymbols: ["NET7_0_OR_GREATER"]));

    private async Task<(GeneratorDriver Driver, CSharpCompilation Compilation)> Run()
    {
        var compilation = CSharpCompilation.Create(
            "Server",
            [Parse(AttributeSources), Parse(Events), Parse(Hosts), Parse(Joint)],
            FrameworkReferences.Concat(new[] { typeof(IEventPublisher), typeof(ServerSentEventsClients), typeof(SignalREventHost) }.Select(t => TestProjectBuilder.Reference(t.Assembly.Location))),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
        );
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new ServerSentEventsGenerator().AsSourceGenerator(), new SignalRGenerator().AsSourceGenerator(), new EventHostsGenerator().AsSourceGenerator()],
            parseOptions: (CSharpParseOptions)compilation.SyntaxTrees[0].Options,
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true)
        );
        driver = driver.RunGenerators(compilation, TestContext.CancellationToken);
        await driver.GetRunResult().GeneratedTrees.Any(t => t.ToString().Contains("\"countdown.held\"", StringComparison.Ordinal)).Should().BeTrue();
        return (driver, compilation);
    }

    private static IncrementalStepRunReason[] Reasons(GeneratorDriver driver, string step) =>
        [.. driver.GetRunResult()
              .Results.SelectMany(r => r.TrackedSteps.TryGetValue(step, out var runs) ? runs : [])
              .SelectMany(run => run.Outputs.Select(o => o.Reason))];
}
