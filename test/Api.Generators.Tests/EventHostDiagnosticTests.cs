using Rocket.Surgery.LaunchPad.Analyzers.Api.CodeFixes;

namespace Api.Generators.Tests;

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
    [Arguments("LPAD4004", "Characters", $"[Event(Name = \"rocket launched\")] public record Launched; [Event(Name = \"\")] public record Nameless; {Host} [Sends<Launched>] [Sends<Nameless>] {Launch}")]
    [Arguments("LPAD4004", "Reserved", $"[Event(Name = \"error\")] public record Failed; public record Open; {Host} [Sends<Failed>] [Sends<Open>] {Launch}")]
    [Arguments("LPAD4005", "SameName", $"public static class Other {{ public record RocketLaunched; }} [Event(Name = \"RocketLaunched\")] public record Launched; {Host} [Sends<RocketLaunched>] [Sends<Launched>] [Sends<Other.RocketLaunched>] {Launch}")]
    [Arguments("LPAD4006", "NotATypeOfItsOwn", $"public enum Pad {{ A }} public delegate void Raised(); {Host} [Sends<object>] [Sends<string>] [Sends<int>] [Sends<int?>] [Sends<RocketLaunched[]>] [Sends<Pad>] [Sends<Raised>] {Launch}")]
    [Arguments("LPAD4006", "NotAccessible", $"file record Hidden; {Host} [Sends<Hidden>] {Launch}")]
    [Arguments("LPAD4007", "NotANumber", $"{Host} [Sends<RocketLaunched>(Version = \"two\")] [Sends<CountdownHeld>(Version = \"\")] [Sends<Rockets.Retired>(Version = \"1.2.3\")] {Launch}")]
    [Arguments("LPAD4007", "NotADate", $"{Host} [Sends<RocketLaunched>(Version = \"2024-13-01\")] [Sends<CountdownHeld>(Version = \"2024-12\")] [Sends<Rockets.Retired>(Version = \"2.1-beta.\")] {Launch}")]
    [Arguments("LPAD4008", "SameRoute", $"{Host} [Sends<RocketLaunched>] {Launch} [EventHost(EventTransport.ServerSentEvents, Group = \"Launch\")] [Sends<CountdownHeld>] public static partial class CrewEvents;")]
    [Arguments("LPAD4008", "SameHubRoute", $"{SignalR} [Sends<RocketLaunched>] {Launch} [EventHost(EventTransport.SignalR, Group = \"Launch\")] [Sends<CountdownHeld>] public static partial class CrewEvents;")]
    [Arguments("LPAD4008", "SameRouteOverTwoTransports", $"{Host} [Sends<RocketLaunched>] {Launch} [EventHost(EventTransport.SignalR, Group = \"launch\")] [Sends<CountdownHeld>] public static partial class CrewEvents;")]
    [Arguments("LPAD4009", "NoEvents", $"{Host} {Launch}")]
    [Arguments("LPAD4009", "NoHost", $"[Sends<RocketLaunched>] {Launch}")]
    [Arguments("LPAD4010", "Both", $"[EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true, Policy = [\"badge\"], Roles = [\"director\"])] [Sends<RocketLaunched>] {Launch}")]
    [Arguments("LPAD4020", "DiffersOnlyInCase", $"[Event(Name = \"Countdown.Held\")] public record Paused; {SignalR} [Sends<CountdownHeld>] [Sends<Paused>] {Launch}")]
    public async Task Should_Report(string id, string name, string source)
    {
        var builder = await EventServer(withPackages: id != "LPAD4002");
        var result = await builder.AddSources(Source(source)).Build().GenerateAsync(TestContext.CancellationToken);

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
        var result = await builder.WithCodeFix<MakeHostPartialCodeFix>()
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
                          .AddSources(Source($"[Event(Name = \"Countdown.Held\")] public record Paused; {Host} [Sends<CountdownHeld>] [Sends<Paused>] {Launch}"))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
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

        var source = result.FinalCompilation.SyntaxTrees.Single(t => t.FilePath.EndsWith($"LaunchEvents.{transport}.g.cs", StringComparison.Ordinal)).ToString();
        await source.Should().Contain("RequireAuthorization(\"badge\")");
        await source.Should().NotContain("AllowAnonymous");
    }

    private static string Source(string body) => Usings + $$"""

        namespace Sample.Host
        {
            {{body}}
        }
        """;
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

        AssertCompiles(result);
        await result.Results.Values.SelectMany(r => r.Diagnostics).Should().BeEmpty();
    }
}
