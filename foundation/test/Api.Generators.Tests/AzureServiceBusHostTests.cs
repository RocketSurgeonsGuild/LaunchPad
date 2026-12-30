using Microsoft.CodeAnalysis.CSharp;
using Microsoft.EntityFrameworkCore;

using Rocket.Surgery.Extensions.Testing.SourceGenerators;
using Rocket.Surgery.LaunchPad.Analyzers.Events;
using Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

namespace Api.Generators.Tests;

/// <summary>
///     An event host over Azure Service Bus gets the method that registers the topic of each event it lists, and the outbox of a DbContext that
///     keeps the event until it is sent.
/// </summary>
public class AzureServiceBusHostTests() : EventHostTest()
{
    private const string Launch = "public static partial class LaunchEvents;";
    private const string Host = "[EventHost(EventTransport.AzureServiceBus)]";
    private const string Context = "public class LaunchContext(Microsoft.EntityFrameworkCore.DbContextOptions<LaunchContext> options) : Microsoft.EntityFrameworkCore.DbContext(options);";

    // Beside a host over server-sent events, which can list the same events.
    [Test]
    public async Task Should_Write_The_Method_Of_Each_Host()
    {
        var result = await ( await ServiceBusServer() ).AddSources(
                                                            Usings + $$"""
                                                            namespace Sample.Host
                                                            {
                                                                {{Context}}
                                                                public class CrewContext : Microsoft.EntityFrameworkCore.DbContext;

                                                                [EventHost(EventTransport.AzureServiceBus, DbContext = typeof(LaunchContext))]
                                                                [Sends<RocketLaunched>(Audience = ApiAudience.Public, Version = "2")]
                                                                [Sends<CountdownHeld>]
                                                                [Sends<Outcome>]
                                                                [Sends<Changed<RocketLaunched>>]
                                                                public static partial class LaunchEvents;

                                                                [EventHost(EventTransport.AzureServiceBus, DbContext = typeof(CrewContext))]
                                                                [Sends<Rockets.Retired>]
                                                                internal static partial class CrewEvents;

                                                                [EventHost(EventTransport.ServerSentEvents)]
                                                                [Sends<RocketLaunched>]
                                                                public static partial class LaunchUpdates;
                                                            }
                                                            """,
                                                            Joint
                                                        )
                                                       .Build()
                                                       .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Verify(result);
    }

    // A project's own DbContext comes before those of its libraries, and a base class to derive from is none.
    [Test]
    [Arguments($"namespace Sample.Host {{ {Context} }}", "Sample.Host.LaunchContext")]
    [Arguments("namespace Sample.Host { public abstract class Base : Microsoft.EntityFrameworkCore.DbContext; public class Mine : Base; }", "Sample.Host.Mine")]
    [Arguments("namespace Sample.Host { public class Any<T> : Microsoft.EntityFrameworkCore.DbContext; public class Mine : Any<int>; }", "Sample.Host.Mine")]
    [Arguments("", "Sample.Contracts.SharedContext")]
    public async Task Should_Find_The_Only_DbContext(string source, string expected)
    {
        var result = await ( await ServiceBusServer(Events + "\nnamespace Sample.Contracts { public class SharedContext : Microsoft.EntityFrameworkCore.DbContext; }") )
                          .AddSources(Usings + $"{Host} [Sends<RocketLaunched>] {Launch}", source)
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Generated(result).Should().Contain($"AddOutboxEvent<global::{expected}, global::Sample.Contracts.RocketLaunched>(services, \"LaunchEvents\", \"RocketLaunched\"");
    }

    [Test]
    public async Task Should_Allow_An_Obsolete_Event()
    {
        var result = await ( await ServiceBusServer() )
                          .AddSources(Usings + $"#pragma warning disable CS0618\n{Host} [Sends<Liftoff>] {Launch}\n{Context}")
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await result.FinalDiagnostics.Where(d => d.Id is "CS0612" or "CS0618").Should().BeEmpty();
    }

    [Test]
    [Arguments("LPAD4002", "AzureServiceBus", $"{Host} [Sends<RocketLaunched>] {Launch} {Context}")]
    [Arguments("LPAD4011", "AzureServiceBus", $"[Microsoft.AspNetCore.Authorization.Authorize] {Host} [Sends<RocketLaunched>] {Launch} {Context}")]
    [Arguments("LPAD4030", "None", $"{Host} [Sends<RocketLaunched>] {Launch}")]
    [Arguments("LPAD4030", "Several", $"{Host} [Sends<RocketLaunched>] {Launch} {Context} public class CrewContext : Microsoft.EntityFrameworkCore.DbContext;")]
    [Arguments("LPAD4031", "NotADbContext", $"[EventHost(EventTransport.AzureServiceBus, DbContext = typeof(RocketLaunched))] [Sends<RocketLaunched>] {Launch} {Context}")]
    [Arguments("LPAD4031", "Abstract", $"[EventHost(EventTransport.AzureServiceBus, DbContext = typeof(Base))] [Sends<RocketLaunched>] {Launch} public abstract class Base : Microsoft.EntityFrameworkCore.DbContext;")]
    [Arguments("LPAD4032", "Ends", $"[Event(Name = \"-launched\")] public record First; [Event(Name = \"launched.\")] public record Last; {Host} [Sends<First>] [Sends<Last>] [Sends<RocketLaunched>] {Launch} {Context}")]
    [Arguments("LPAD4033", "TwoHosts", $"{Host} [Sends<RocketLaunched>] {Launch} {Host} [Sends<RocketLaunched>] public static partial class CrewEvents; {Context}")]
    [Arguments("LPAD4033", "Case", $"public record Rocketlaunched; {Host} [Sends<RocketLaunched>] [Sends<Rocketlaunched>] {Launch} {Context}")]
    [Arguments("LPAD4034", "ClientSettings", $"[EventHost(EventTransport.AzureServiceBus, Group = \"launch\", Policy = [\"badge\"], AllowAnonymous = true)] [Sends<RocketLaunched>] {Launch} {Context}")]
    [Arguments("LPAD4034", "DbContext", $"[EventHost(EventTransport.ServerSentEvents, DbContext = typeof(LaunchContext))] [Sends<RocketLaunched>] {Launch} {Context}")]
    public async Task Should_Report(string id, string name, string source)
    {
        var result = await ( await ServiceBusServer(withPackages: id != "LPAD4002") )
                          .AddSources(Usings + $"namespace Sample.Host {{ {source} }}")
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result, settings => settings.UseDirectory(Path.Combine("snapshots", "diagnostics")).UseFileName($"{id}.{name}"));
    }

    private static string Generated(GeneratorTestResults result) =>
        result.FinalCompilation.SyntaxTrees.Single(t => t.FilePath.EndsWith("LaunchEvents.AzureServiceBus.g.cs", StringComparison.Ordinal)).ToString();

    private async Task<TestProjectBuilder> ServiceBusServer(string events = Events, bool withPackages = true) =>
        Server(Mediator.Keryx, await CompileContracts(Mediator.Keryx, events, typeof(DbContext).Assembly), withMinimalApi: false)
           .WithLanguageVersion(LanguageVersion.Preview)
           .WithGenerator<AzureServiceBusGenerator>()
           .WithGenerator<ServerSentEventsGenerator>()
           .WithGenerator<EventHostsGenerator>()
           .WithAnalyzer<EventHostAnalyzer>()
           .AddReferences(typeof(Rocket.Surgery.LaunchPad.Foundation.Problem).Assembly, typeof(Rocket.Surgery.LaunchPad.Events.EventHostMetadata).Assembly, typeof(Rocket.Surgery.LaunchPad.Events.IEventPublisher).Assembly, typeof(DbContext).Assembly, typeof(Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents.ServerSentEventsClients).Assembly, typeof(Rocket.Surgery.LaunchPad.AspNetCore.EventHostAuthorization).Assembly)
           .AddReferences(withPackages ? [typeof(TopicServiceCollectionExtensions).Assembly, typeof(OutboxServiceCollectionExtensions).Assembly] : []);
}

/// <summary>LPAD1030 for event hosts over Azure Service Bus: an event without source generated JSON metadata can't be kept in the outbox.</summary>
public class AzureServiceBusJsonMetadataTests() : EventHostTest()
{
    protected override bool ReportsJsonMetadata => true;

    [Test]
    public async Task Should_Report_An_Event_No_Context_Declares()
    {
        var result = await ( await EventServer() )
                          .WithGenerator<AzureServiceBusGenerator>()
                          .AddReferences(typeof(DbContext).Assembly, typeof(TopicServiceCollectionExtensions).Assembly, typeof(OutboxServiceCollectionExtensions).Assembly)
                          .AddSources(
                               Usings + """
                               [EventHost(EventTransport.AzureServiceBus)]
                               [Sends<RocketLaunched>]
                               public static partial class LaunchEvents;
                               public class LaunchContext : Microsoft.EntityFrameworkCore.DbContext;
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await result.Results[typeof(AzureServiceBusGenerator)].Diagnostics.Select(d => d.Id).Should().BeEquivalentTo(["LPAD1030"]);
    }
}
