using Microsoft.CodeAnalysis;

using Rocket.Surgery.Extensions.Testing.SourceGenerators;
using Rocket.Surgery.LaunchPad.Analyzers.Eventing;
using Rocket.Surgery.LaunchPad.Analyzers.Json;

namespace Generators.Eventing.Tests;

/// <summary>
///     Each event host diagnostic (LPAD4001 and up), with hosts that raise exactly that one, snapshotted into
///     <c>snapshots/diagnostics/{id}.{case}</c>. The final compilation's errors are in the snapshot too, so it shows what else goes wrong.
/// </summary>
public class EventHostDiagnosticTests() : EventHostTest()
{
    private const string Host = "[EventHost(EventTransport.ServerSentEvents)]";
    private const string SignalR = "[EventHost(EventTransport.SignalR)]";
    private const string Launch = "public static partial class LaunchEvents;";

    [Test]
    [Arguments("LPAD4001", "NotPartial", $"{Host} [Sends<RocketLaunched>] public static class LaunchEvents {{ }}")]
    [Arguments("LPAD4001", "NotStatic", $"{Host} [Sends<RocketLaunched>] public partial class LaunchEvents;")]
    [Arguments("LPAD4001", "Generic", $"{Host} [Sends<RocketLaunched>] public static partial class LaunchEvents<T>;")]
    [Arguments("LPAD4001", "Nested", $"public static partial class Hosts {{ {Host} [Sends<RocketLaunched>] {Launch} }}")]
    [Arguments("LPAD4002", "ServerSentEvents", $"{Host} [Sends<RocketLaunched>] {Launch}")]
    [Arguments("LPAD4002", "SignalR", $"{SignalR} [Sends<RocketLaunched>] {Launch}")]
    [Arguments("LPAD4003", "SameAudience", $"{Host} [Sends<RocketLaunched>] [Sends<RocketLaunched>] {Launch}")]
    [Arguments("LPAD4003", "OtherVersion", $"{Host} [Sends<RocketLaunched>(Version = \"1\")] [Sends<RocketLaunched>(Audience = ApiAudience.Public, Version = \"2\")] {Launch}")]
    [Arguments("LPAD4004", "Characters", $"[Event(Name = \"rocket launched\")] public partial record Launched; [Event(Name = \"\")] public partial record Nameless; {Host} [Sends<Launched>] [Sends<Nameless>] {Launch}")]
    [Arguments("LPAD4004", "Reserved", $"[Event(Name = \"error\")] public partial record Failed; [Event] public partial record Open; {Host} [Sends<Failed>] [Sends<Open>] {Launch}")]
    [Arguments("LPAD4005", "SameName", $"public static partial class Other {{ [Event] public partial record RocketLaunched; }} [Event(Name = \"RocketLaunched\")] public partial record Launched; {Host} [Sends<RocketLaunched>] [Sends<Launched>] [Sends<Other.RocketLaunched>] {Launch}")]
    [Arguments("LPAD4006", "NotATypeOfItsOwn", $"public enum Pad {{ A }} public delegate void Raised(); {Host} [Sends<object>] [Sends<string>] [Sends<int>] [Sends<int?>] [Sends<RocketLaunched[]>] [Sends<Pad>] [Sends<Raised>] {Launch}")]
    [Arguments("LPAD4006", "NotAccessible", $"[Event] file partial record Hidden; {Host} [Sends<Hidden>] {Launch}")]
    [Arguments("LPAD4007", "NotANumber", $"{Host} [Sends<RocketLaunched>(Version = \"two\")] [Sends<CountdownHeld>(Version = \"\")] [Sends<Rockets.Retired>(Version = \"1.2.3\")] {Launch}")]
    [Arguments("LPAD4007", "NotADate", $"{Host} [Sends<RocketLaunched>(Version = \"2024-13-01\")] [Sends<CountdownHeld>(Version = \"2024-12\")] [Sends<Rockets.Retired>(Version = \"2.1-beta.\")] {Launch}")]
    [Arguments("LPAD4008", "SameRoute", $"{Host} [Sends<RocketLaunched>] {Launch} [EventHost(EventTransport.ServerSentEvents, Group = \"Launch\")] [Sends<CountdownHeld>] public static partial class CrewEvents;")]
    [Arguments("LPAD4008", "SameHubRoute", $"{SignalR} [Sends<RocketLaunched>] {Launch} [EventHost(EventTransport.SignalR, Group = \"Launch\")] [Sends<CountdownHeld>] public static partial class CrewEvents;")]
    [Arguments("LPAD4008", "SameRouteOverTwoTransports", $"{Host} [Sends<RocketLaunched>] {Launch} [EventHost(EventTransport.SignalR, Group = \"launch\")] [Sends<CountdownHeld>] public static partial class CrewEvents;")]
    [Arguments("LPAD4009", "NoEvents", $"{Host} {Launch}")]
    [Arguments("LPAD4009", "NoHost", $"[Sends<RocketLaunched>] {Launch}")]
    [Arguments("LPAD4010", "Both", $"[EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true, Policy = [\"badge\"], Roles = [\"director\"])] [Sends<RocketLaunched>] {Launch}")]
    [Arguments("LPAD4011", "ServerSentEvents", $"[Microsoft.AspNetCore.Authorization.Authorize(Roles = \"director\")] {Host} [Sends<RocketLaunched>] {Launch}")]
    [Arguments("LPAD4011", "SignalR", $"{SignalR} [Sends<RocketLaunched>] {Launch} [Microsoft.AspNetCore.Authorization.AllowAnonymous] static partial class LaunchEvents;")]
    [Arguments("LPAD4011", "Limits", $"[Microsoft.AspNetCore.Cors.EnableCors(\"front-end\")] [Microsoft.AspNetCore.Cors.DisableCors] [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(\"slow\")] [Microsoft.AspNetCore.RateLimiting.DisableRateLimiting] [Microsoft.AspNetCore.Antiforgery.RequireAntiforgeryToken] {Host} [Sends<RocketLaunched>] {Launch}")]
    [Arguments("LPAD4012", "Events", $"[Event(Name = Missing.Name)] public partial record Launched; {Host} [Sends<Launched>] [Sends<RocketLaunched>(Version = Missing.Version)] [Sends<CountdownHeld>(Audience = (ApiAudience)Missing.Audience)] {Launch} {SignalR} [Sends<Launched>] public static partial class CrewEvents;")]
    [Arguments("LPAD4012", "Settings", $"[EventHost(EventTransport.ServerSentEvents, Policy = [\"\"], Roles = [], AuthenticationSchemes = [\"Badge,Bearer\"])] [Sends<RocketLaunched>] {Launch}")]
    [Arguments("LPAD4020", "DiffersOnlyInCase", $"[Event(Name = \"Countdown.Held\")] public partial record Paused; {SignalR} [Sends<CountdownHeld>] [Sends<Paused>] {Launch}")]
    [Arguments("LPAD4013", "Kinds", "[Event] public record First; [Event(Name = \"second\")] public readonly record struct Second; [Event] public interface Third; [Event] public union Fourth(First, Second); [Event] public partial record Fifth;")]
    [Arguments("LPAD4013", "Nested", "public static class Outer { public static partial class Middle { public class Inner { [Event] public record Deep; [Event] public partial record Half; } } }")]
    [Arguments("LPAD4014", "NotMarked", $"public record Derived : Base; [Event] public partial record Base; {Host} [Sends<Unmarked>] [Sends<Derived>] [Sends<RocketLaunched>] {Launch}")]
    public async Task Should_Report(string id, string name, string source)
    {
        var builder = await EventServer(withPackages: id != "LPAD4002");
        var result = await builder.AddSources(Source(source)).ExpectCompilerDiagnostics(Unreadable(source)).Build().GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result, settings => settings.UseDirectory(Path.Combine("snapshots", "diagnostics")).UseFileName($"{id}.{name}"));
    }

    [Test]
    [Arguments("class")]
    [Arguments("static class")]
    [Arguments("partial class")]
    public async Task Should_Make_A_Host_Static_Partial(string declaration)
    {
        AttributesInHostSource = true;
        var builder = await EventServer();
        var result = await builder.WithCodeFix<MakeEventHostPartialCodeFix>()
                                  .AddSources(Source($"{Host}\n    [Sends<RocketLaunched>]\n    public {declaration} LaunchEvents {{ }}") + "\n" + AttributeSources)
                                  .Build()
                                  .GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result, settings => settings.UseDirectory(Path.Combine("snapshots", "diagnostics")).UseFileName($"LPAD4001.CodeFix.{declaration.Replace(' ', '-')}"));
    }

    // A client over server-sent events tells names that differ in case apart.
    [Test]
    public async Task Should_Allow_Names_That_Differ_Only_In_Case_Over_Server_Sent_Events()
    {
        var result = await ( await EventServer() )
                          .AddSources(Source($"[Event(Name = \"Countdown.Held\")] public partial record Paused; {Host} [Sends<CountdownHeld>] [Sends<Paused>] {Launch}"))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await result.AnalyzerResults.Values.SelectMany(r => r.Diagnostics).Should().BeEmpty();
    }

    // Whatever else is wrong with a host, what is right about it is generated, and a mistake never opens it to everyone.
    [Test]
    [Arguments("ServerSentEvents")]
    [Arguments("SignalR")]
    public async Task Should_Not_Allow_Anonymous_Clients_On_A_Host_That_Also_Asks_For_A_Policy(string transport)
    {
        var result = await ( await EventServer() )
                          .AddSources(Source($"[EventHost(EventTransport.{transport}, AllowAnonymous = true, Policy = [\"badge\"])] [Sends<RocketLaunched>] {Launch}"))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        var source = result.FinalCompilation.SyntaxTrees.Single(t => t.FilePath.Contains($"LaunchEvents.{transport}.", StringComparison.Ordinal)).ToString();
        await source.Should().Contain("RequireAuthorization(\"badge\")");
        await source.Should().NotContain("AllowAnonymous");
    }

    // Whatever asks for authorization on the class is ignored, wherever it comes from, so the host isn't served, nor registered.
    [Test]
    [MatrixDataSource]
    public async Task Should_Not_Generate_A_Host_With_An_Authorization_Attribute(
        [Matrix("ServerSentEvents", "SignalR")] string transport,
        [Matrix("Microsoft.AspNetCore.Authorization.Authorize", "Microsoft.AspNetCore.Authorization.AllowAnonymous", "CrewOnly", "Badge", "Open", "CrewFilter", "Permission", "Scope", "Microsoft.AspNetCore.Routing.Host(\"*:9090\")",
            "Microsoft.AspNetCore.Cors.EnableCors(\"front-end\")", "Microsoft.AspNetCore.Cors.DisableCors", "Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(\"slow\")",
            "Microsoft.AspNetCore.RateLimiting.DisableRateLimiting", "Microsoft.AspNetCore.Antiforgery.RequireAntiforgeryToken")] string attribute
    )
    {
        const string attributes = """
            public sealed class CrewOnlyAttribute() : Microsoft.AspNetCore.Authorization.AuthorizeAttribute("crew");
            public sealed class BadgeAttribute : System.Attribute, Microsoft.AspNetCore.Authorization.IAuthorizationRequirementData
            {
                public System.Collections.Generic.IEnumerable<Microsoft.AspNetCore.Authorization.IAuthorizationRequirement> GetRequirements() => [];
            }
            public sealed class OpenAttribute : System.Attribute, Microsoft.AspNetCore.Authorization.IAllowAnonymous;
            public sealed class CrewFilterAttribute : System.Attribute, Microsoft.AspNetCore.Mvc.Filters.IAuthorizationFilter
            {
                public void OnAuthorization(Microsoft.AspNetCore.Mvc.Filters.AuthorizationFilterContext context) { }
            }
            public sealed class PermissionAttribute() : Microsoft.AspNetCore.Mvc.TypeFilterAttribute(typeof(CrewFilterAttribute));
            public sealed class ScopeAttribute : System.Attribute, Microsoft.Identity.Web.IAuthRequiredScopeMetadata;
            } namespace Microsoft.Identity.Web { public interface IAuthRequiredScopeMetadata;
            """;
        await ReportsAndLeavesOut(transport, $"[{attribute}] [EventHost(EventTransport.{transport}, Policy = [\"badge\"])]", "LPAD4011", attributes);
    }

    // The hooks are methods nobody but the generated code calls.
    [Test]
    [Arguments("ServerSentEvents", "ConfigureEndpoint(Microsoft.AspNetCore.Builder.IEndpointConventionBuilder endpoint)")]
    [Arguments("SignalR", "ConfigureConnections(Microsoft.AspNetCore.Http.Connections.HttpConnectionDispatcherOptions options)")]
    public async Task Should_Not_Generate_A_Host_With_An_Authorization_Attribute_On_A_Hook(string transport, string hook) =>
        await ReportsAndLeavesOut(
            transport,
            $"[EventHost(EventTransport.{transport})]",
            "LPAD4011",
            $"static partial class LaunchEvents {{ [Microsoft.AspNetCore.Authorization.Authorize(Roles = \"director\")] static partial void {hook} {{ }} }}",
            // the hook of a host that isn't generated has no declaration
            "CS0759"
        );

    // Each would ask for less than it says if it were read as a setting that isn't there.
    [Test]
    [MatrixDataSource]
    public async Task Should_Not_Generate_A_Host_With_A_Setting_It_Cannot_Read(
        [Matrix("ServerSentEvents", "SignalR")] string transport,
        [Matrix(
            "Policy = [null!]",
            "Policy = [\"\"]",
            "Policy = [\"crew\", \" \"]",
            "Policy = []",
            "Policy = null!",
            "Policy = [Missing.Policy]",
            "Policy = [\"crew\", Missing.Policy + \"2\"]",
            "Policy = Missing.Policies",
            "Roles = []",
            "Roles = [\"\"]",
            "Roles = [\"pilot,engineer\"]",
            "Roles = [Missing.Role]",
            "AuthenticationSchemes = [\" \"]",
            "AuthenticationSchemes = [\"Badge,Bearer\"]",
            "AuthenticationSchemes = [Missing.Scheme]",
            "AllowAnonymous = Missing.Anonymous",
            "AllowAnonymous = true, Policy = []",
            "AllowAnonymous = true, Policy = [Missing.Policy]",
            "Group = Missing.Group",
            "RoutePrefix = Missing.Prefix + \"/x\""
        )]
        string settings
    ) => await ReportsAndLeavesOut(transport, $"[EventHost(EventTransport.{transport}, {settings})]", "LPAD4012", compiler: Unreadable(settings));

    // Only the event is left out: sent as Launched, or described in another document, it would reach nobody or the wrong readers.
    [Test]
    [MatrixDataSource]
    public async Task Should_Leave_Out_An_Event_It_Cannot_Read(
        [Matrix("ServerSentEvents", "SignalR")] string transport,
        [Matrix("[Sends<Launched>]", "[Sends<CountdownHeld>(Version = Policies.Version)]", "[Sends<CountdownHeld>(Audience = (ApiAudience)Policies.Night)]")] string listing
    )
    {
        var result = await ( await EventServer() )
                          .WithGenerator<PoliciesGenerator>()
                          .AddSources(Source($"[Event(Name = Policies.Crew)] public partial record Launched; [EventHost(EventTransport.{transport})] [Sends<RocketLaunched>] {listing} {Launch}"))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await result.FinalDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error && d.Id.StartsWith("CS", StringComparison.Ordinal)).Should().BeEmpty();
        await Reported(result).Should().BeEquivalentTo(["LPAD4012"]);
        await Generated(result).Should().Contain("global::Sample.Contracts.RocketLaunched");
        await Generated(result).Should().NotContain("global::Sample.Host.Launched");
        await Generated(result).Should().NotContain("global::Sample.Contracts.CountdownHeld");
    }

    // The application compiles, so without the generator's own error nothing would say why the host has no methods.
    [Test]
    public async Task Should_Report_A_Constant_Another_Generator_Writes()
    {
        var result = await ( await EventServer() )
                          .WithGenerator<PoliciesGenerator>()
                          .AddSources(Source($"[EventHost(EventTransport.ServerSentEvents, Policy = [Policies.Crew])] [Sends<RocketLaunched>] {Launch}"))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await result.FinalDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error && d.Id.StartsWith("CS", StringComparison.Ordinal)).Should().BeEmpty();
        await Reported(result).Should().BeEquivalentTo(["LPAD4012"]);
    }

    // A policy is one name, whatever it holds, and other attributes on the class are the application's to use.
    [Test]
    public async Task Should_Accept_A_Policy_With_A_Comma()
    {
        var result = await ( await EventServer() )
                          .AddSources(Source($"[System.ComponentModel.Description(\"Launches\")] [EventHost(EventTransport.ServerSentEvents, Policy = [\"crew, night\"], AllowAnonymous = false)] [Sends<RocketLaunched>] {Launch}"))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Reported(result).Should().BeEmpty();
        await Generated(result).Should().Contain("RequireAuthorization(\"crew, night\")");
    }

    // MVC's own attributes that are about the request and not the caller keep nobody out, so nothing is missing where they have no effect.
    [Test]
    [Arguments("Microsoft.AspNetCore.Mvc.RequestSizeLimit(1_000)")]
    [Arguments("Microsoft.AspNetCore.Mvc.ResponseCache(NoStore = true)")]
    public async Task Should_Accept_An_Attribute_That_Restricts_No_Caller(string attribute)
    {
        var result = await ( await EventServer() )
                          .AddSources(Source($"[{attribute}] [EventHost(EventTransport.ServerSentEvents)] [Sends<RocketLaunched>] {Launch}"))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Reported(result).Should().BeEmpty();
    }

    // The error can be turned off, so what is generated decides; the host beside it stays.
    private async Task ReportsAndLeavesOut(string transport, string host, string id, string types = "", params string[] compiler)
    {
        var result = await ( await EventServer() )
                          .AddSources(Source($"{host} [Sends<RocketLaunched>] {Launch} [EventHost(EventTransport.{transport})] [Sends<RocketLaunched>] public static partial class CrewEvents; {types}"), Joint)
                          .ExpectCompilerDiagnostics(compiler)
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Reported(result).Distinct().Should().BeEquivalentTo([id]);
        await Generated(result).Should().NotContain("LaunchEvents");
        await Generated(result).Should().Contain("MapCrewEvents");
        await Generated(result).Should().Contain("AddCrewEvents(services)");
    }

    // The names of Missing stand for what the generator can't read; the compiler doesn't find them either.
    private static string[] Unreadable(string source) => source.Contains("Missing.", StringComparison.Ordinal) ? ["CS0103"] : [];

    private static IEnumerable<string> Reported(GeneratorTestResults result) =>
        result.Results.Values.SelectMany(r => r.Diagnostics).Concat(result.AnalyzerResults.Values.SelectMany(r => r.Diagnostics)).Select(d => d.Id).Where(id => id.StartsWith("LPAD4", StringComparison.Ordinal));

    private static string Generated(GeneratorTestResults result) =>
        string.Concat(result.FinalCompilation.SyntaxTrees.Where(t => t.FilePath.EndsWith(".g.cs", StringComparison.Ordinal)).Select(t => t.ToString()));

    private static string Source(string body) => Usings + $$"""

        namespace Sample.Host
        {
            {{body}}
        }
        """;
}

/// <summary>Writes a constant that no other generator can see.</summary>
public sealed class PoliciesGenerator : IIncrementalGenerator
{
    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context) =>
        context.RegisterSourceOutput(context.CompilationProvider, static (output, _) => output.AddSource("Policies.g.cs", "#pragma warning disable CS1591\nnamespace Sample.Host { public static class Policies { public const string Crew = \"crew\"; public const int Night = 2; public const string Version = \"2\"; } }"));
}

/// <summary>
///     LPAD1030 for event hosts: every event a host lists needs source generated JSON metadata, or publishing it throws.
/// </summary>
public class EventJsonMetadataTests() : EventHostTest()
{
    private static string Host(string transport) => Usings + $"""
        [EventHost(EventTransport.{transport})]
        [Sends<RocketLaunched>]
        [Sends<Outcome>]
        public static partial class LaunchEvents;

        [EventHost(EventTransport.{transport})]
        [Sends<RocketLaunched>]
        public static partial class CrewEvents;
        """;

    protected override bool ReportsJsonMetadata => true;

    [Test]
    public async Task Should_Report_An_Event_No_Context_Declares()
    {
        AttributesInHostSource = true;
        var result = await ( await EventServer() )
                          .WithCodeFix<AddJsonSerializableCodeFix>()
                          .AddSources(Host("ServerSentEvents") + "\n" + AttributeSources)
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result);
    }

    // The property of the context a type gets has its name, which is no name in C# for a type @class.
    [Test]
    public async Task Should_Declare_An_Event_Whose_Name_Is_A_Keyword()
    {
        AttributesInHostSource = true;
        var host = Usings + """
            [Event] public sealed partial record @class(string Name);

            [EventHost(EventTransport.ServerSentEvents)]
            [Sends<@class>]
            public static partial class LaunchEvents;
            """;
        var result = await ( await EventServer() )
                          .WithCodeFix<AddJsonSerializableCodeFix>()
                          .AddSources(host + "\n" + AttributeSources)
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result);
    }

    [Test]
    public async Task Should_Report_An_Event_Of_A_SignalR_Host_No_Context_Declares()
    {
        var result = await ( await EventServer() ).AddSources(Host("SignalR")).Build().GenerateAsync(TestContext.CancellationToken);

        // Each event once, however many hosts list it.
        await result.Results.Values.SelectMany(r => r.Diagnostics).Select(d => d.Id).Should().BeEquivalentTo(["LPAD1030", "LPAD1030"]);
    }

    [Test]
    [Arguments("ServerSentEvents")]
    [Arguments("SignalR")]
    public async Task Should_Not_Report_An_Event_A_Context_Declares(string transport)
    {
        var result = await ( await EventServer() )
                          .AddSources(
                               Host(transport),
                               """
                               [System.Text.Json.Serialization.JsonSerializable(typeof(Sample.Contracts.RocketLaunched))]
                               [System.Text.Json.Serialization.JsonSerializable(typeof(Sample.Contracts.Outcome))]
                               public abstract partial class EventsJsonContext : System.Text.Json.Serialization.JsonSerializerContext
                               {
                                   protected EventsJsonContext() : base(null) { }
                               }
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await result.Results.Values.SelectMany(r => r.Diagnostics).Should().BeEmpty();
    }
}
