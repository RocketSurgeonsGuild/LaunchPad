using Microsoft.CodeAnalysis.CSharp;
using Microsoft.EntityFrameworkCore;
using Rocket.Surgery.LaunchPad.Analyzers.Events;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;
using Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

namespace Api.Generators.Tests;

/// <summary>
///     An event host over Azure Service Bus that receives events gets the registrations of its subscriptions, each with the one request the
///     application, or a library of it, derives from <c>Received&lt;T&gt;</c>.
/// </summary>
public class ReceivedEventTests() : EventHostTest()
{
    private const string Launch = "public static partial class LaunchEvents;";
    private const string Host = "[EventHost(EventTransport.AzureServiceBus, Subscription = \"crew\")]";
    private const string NoInbox = "[EventHost(EventTransport.AzureServiceBus, Subscription = \"crew\", Inbox = false)]";
    private const string Context = "public class LaunchContext(Microsoft.EntityFrameworkCore.DbContextOptions<LaunchContext> options) : Microsoft.EntityFrameworkCore.DbContext(options);";
    private const string OnLaunched = "public static partial class OnLaunched { public sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event); }";

    // One request is in the project, behind a base class of its own, and one in the library of the events.
    [Test]
    public async Task Should_Register_The_Subscription_Of_Each_Received_Event()
    {
        var result = await ( await ReceivingServer(
                               Events
                             + """

                               namespace Sample.Contracts
                               {
                                   public static class OnRetired { public sealed record Message(Rockets.Retired Event) : Received<Rockets.Retired>(Event); }
                                   internal static class Other { public sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event); }
                               }
                               """
                           ) ).AddSources(
                                   Usings
                                 + $$"""
                                   namespace Sample.Host
                                   {
                                       {{Context}}

                                       [EventHost(EventTransport.AzureServiceBus, DbContext = typeof(LaunchContext), Subscription = "crew")]
                                       [Sends<RocketLaunched>(Audience = ApiAudience.Public, Version = "2")]
                                       [Receives<RocketLaunched>]
                                       public static partial class LaunchEvents;

                                       [EventHost(EventTransport.AzureServiceBus, Subscription = "crew")]
                                       [Receives<Rockets.Retired>(Audience = ApiAudience.Private)]
                                       internal static partial class CrewEvents;

                                       public abstract record Handled<T>(T Event, string? Note = null) : Received<T>(Event) where T : notnull;
                                       public sealed record Launched(RocketLaunched Event, string? Note = null) : Handled<RocketLaunched>(Event, Note);
                                   }
                                   """,
                                   Joint
                               )
                              .Build()
                              .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await Verify(result);
    }

    // It keeps no event, sent or received, so it needs neither a DbContext nor the packages of the outbox and the inbox.
    [Test]
    public async Task Should_Need_No_DbContext_To_Receive_Without_An_Inbox()
    {
        var result = await ( await ReceivingServer(packages: [typeof(SubscriptionServiceCollectionExtensions), typeof(EventReceiver)]) )
                          .AddSources(Usings + $"namespace Sample.Host {{ {NoInbox} [Receives<RocketLaunched>] {Launch} {OnLaunched} }}")
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await result.AnalyzerResults.Values.SelectMany(r => r.Diagnostics).Should().BeEmpty();
        await result.FinalCompilation.SyntaxTrees.Any(tree => tree.ToString().Contains("AddInboxEvent", StringComparison.Ordinal)).Should().BeFalse();
    }

    // Only the generators can't read them, so without their error nothing would say why an application receives nothing: the host with the
    // subscription isn't registered, and the topic or the document of an event would be another one.
    [Test]
    [Arguments("[EventHost(EventTransport.AzureServiceBus, Subscription = Policies.Crew)] [Receives<RocketLaunched>]")]
    [Arguments($"{Host} [Receives<RocketLaunched>(Audience = (ApiAudience)Policies.Night)]")]
    [Arguments($"{Host} [Receives<RocketLaunched>(Version = Policies.Version)]")]
    [Arguments("[EventHost(EventTransport.AzureServiceBus)] [Sends<Launched>]")]
    public async Task Should_Report_A_Constant_Another_Generator_Writes(string host)
    {
        var result = await ( await ReceivingServer() )
                          .WithGenerator<PoliciesGenerator>()
                          .AddSources(Usings + $"namespace Sample.Host {{ {host} {Launch} [Event(Name = Policies.Crew)] public record Launched; {OnLaunched} {Context} }}")
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await result.FinalDiagnostics.Where(d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error && d.Id.StartsWith("CS", StringComparison.Ordinal)).Should().BeEmpty();
        await result.Results.Values.SelectMany(r => r.Diagnostics).Concat(result.AnalyzerResults.Values.SelectMany(r => r.Diagnostics))
                    .Select(d => d.Id).Where(id => id.StartsWith("LPAD4", StringComparison.Ordinal)).Should().BeEquivalentTo(["LPAD4012"]);
        await result.FinalCompilation.SyntaxTrees.Any(t => t.ToString().Contains("\"Launched\"", StringComparison.Ordinal) || t.ToString().Contains("AddInboxEvent", StringComparison.Ordinal)).Should().BeFalse();
    }

    // Warnings are errors in many applications, and the generated code names the request.
    [Test]
    [Arguments("[System.Obsolete(\"Use the other one.\")] public sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event);")]
    [Arguments("[method: System.Diagnostics.CodeAnalysis.SetsRequiredMembers] public sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event) { public required string Pad { get; init; } = \"39A\"; }")]
    public async Task Should_Make_A_Request_That_Is_Obsolete_Or_Sets_Its_Required_Members(string request)
    {
        var result = await ( await ReceivingServer() )
                          .AddSources(Usings + $"namespace Sample.Host {{ {Host} [Receives<RocketLaunched>] {Launch} {request} {Context} }}")
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        AssertCompiles(result);
        await result.AnalyzerResults.Values.SelectMany(r => r.Diagnostics).Should().BeEmpty();
        await result.FinalDiagnostics.Where(d => d.Id is "CS0612" or "CS0618").Should().BeEmpty();
    }

    [Test]
    [Arguments("LPAD4002", "Receiving", $"{Host} [Receives<RocketLaunched>] {Launch} {Context}")]
    [Arguments("LPAD4002", "ReceivingWithoutTransport", $"{Host} [Receives<RocketLaunched>] {Launch} {OnLaunched} {Context}")]
    [Arguments("LPAD4002", "BothWithoutTransport", $"{Host} [Sends<CountdownHeld>] [Receives<RocketLaunched>] {Launch} {OnLaunched} {Context}")]
    [Arguments("LPAD4003", "ReceivedTwice", $"{Host} [Receives<RocketLaunched>] [Receives<RocketLaunched>] {Launch} {OnLaunched} {Context}")]
    [Arguments("LPAD4033", "ReceivedTwice", $"{Host} [Receives<RocketLaunched>] {Launch} {Host} [Receives<RocketLaunched>] public static partial class CrewEvents; {OnLaunched} {Context}")]
    [Arguments("LPAD4033", "SentAndReceived", $"[Event(Name = \"rocketlaunched\")] public record Mine; [EventHost(EventTransport.AzureServiceBus)] [Sends<Mine>] {Launch} {Host} [Receives<RocketLaunched>] public static partial class CrewEvents; {OnLaunched} {Context}")]
    [Arguments("LPAD4034", "Receiving", $"[EventHost(EventTransport.AzureServiceBus, Subscription = \"crew\", DbContext = typeof(LaunchContext), Inbox = false)] [Receives<RocketLaunched>] {Launch} {OnLaunched} {Context}")]
    [Arguments("LPAD4034", "Subscription", $"{Host} [Sends<RocketLaunched>] {Launch} [EventHost(EventTransport.ServerSentEvents, Subscription = \"crew\")] [Sends<RocketLaunched>] public static partial class CrewEvents; {Context}")]
    [Arguments("LPAD4034", "Inbox", $"[EventHost(EventTransport.AzureServiceBus, Inbox = false)] [Sends<RocketLaunched>] {Launch} [EventHost(EventTransport.ServerSentEvents, Inbox = false)] [Sends<RocketLaunched>] public static partial class CrewEvents; {Context}")]
    [Arguments("LPAD4036", "None", $"{Host} [Receives<RocketLaunched>] {Launch} public abstract record Base(RocketLaunched Event) : Received<RocketLaunched>(Event); {Context}")]
    [Arguments("LPAD4036", "Private", $"{Host} [Receives<RocketLaunched>] {Launch} public static class OnLaunched {{ private sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event); }} {Context}")]
    [Arguments("LPAD4036", "Constructor", $"{Host} [Receives<RocketLaunched>] {Launch} public sealed record Message(RocketLaunched Event, int Attempt) : Received<RocketLaunched>(Event); {Context}")]
    [Arguments("LPAD4036", "Required", $"{Host} [Receives<RocketLaunched>] {Launch} public sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event) {{ public required string Pad {{ get; init; }} }} {Context}")]
    [Arguments("LPAD4036", "Hides", $"{Host} [Receives<RocketLaunched>] {Launch} public sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event) {{ public new string Id => Event.ToString(); }} {Context}")]
    [Arguments("LPAD4037", "Several", $"{Host} [Receives<RocketLaunched>] {Launch} {OnLaunched} public sealed record Other(RocketLaunched Event) : Received<RocketLaunched>(Event); {Context}")]
    [Arguments("LPAD4038", "None", $"[EventHost(EventTransport.AzureServiceBus)] [Receives<RocketLaunched>] {Launch} {OnLaunched} {Context}")]
    [Arguments("LPAD4038", "Characters", $"[EventHost(EventTransport.AzureServiceBus, Subscription = \"the crew\")] [Receives<RocketLaunched>] {Launch} {OnLaunched} {Context}")]
    [Arguments("LPAD4038", "TooLong", $"[EventHost(EventTransport.AzureServiceBus, Subscription = \"crew-crew-crew-crew-crew-crew-crew-crew-crew-crew-1\")] [Receives<RocketLaunched>] {Launch} {OnLaunched} {Context}")]
    [Arguments("LPAD4039", "ServerSentEvents", $"[EventHost(EventTransport.ServerSentEvents)] [Receives<RocketLaunched>] [Sends<CountdownHeld>] {Launch} {OnLaunched}")]
    [Arguments("LPAD4040", "None", $"{Host} [Receives<RocketLaunched>] {Launch} {OnLaunched}")]
    [Arguments("LPAD4040", "Several", $"{Host} [Receives<RocketLaunched>] {Launch} {OnLaunched} {Context} public class CrewContext : Microsoft.EntityFrameworkCore.DbContext;")]
    [Arguments("LPAD4041", "Receiving", $"{Host} [Receives<RocketLaunched>] {Launch} {OnLaunched} {Context}")]
    [Arguments("LPAD4041", "SendingToo", $"{Host} [Sends<CountdownHeld>] [Receives<RocketLaunched>] {Launch} {OnLaunched} {Context}")]
    public async Task Should_Report(string id, string name, string source)
    {
        Type[]? packages = id switch
        {
            // Received<T> itself is in the package that is missing.
            "LPAD4002" when name is "Receiving" => [typeof(TopicServiceCollectionExtensions), typeof(SubscriptionServiceCollectionExtensions), typeof(OutboxServiceCollectionExtensions), typeof(InboxServiceCollectionExtensions)],
            // Each direction needs its own package of the transport.
            "LPAD4002" => [typeof(EventReceiver), typeof(OutboxServiceCollectionExtensions), typeof(InboxServiceCollectionExtensions)],
            "LPAD4041" => [typeof(TopicServiceCollectionExtensions), typeof(SubscriptionServiceCollectionExtensions), typeof(EventReceiver), typeof(OutboxServiceCollectionExtensions)],
            _ => null,
        };
        var result = await ( await ReceivingServer(packages: packages) )
                          .AddSources(Usings + $"namespace Sample.Host {{ {source} }}")
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result, settings => settings.UseDirectory(Path.Combine("snapshots", "diagnostics")).UseFileName($"{id}.{name}"));
    }

    [Test]
    [Arguments("Public", "RocketLaunched", "")]
    [Arguments("Nested", "Rockets.Retired", "")]
    [Arguments("Message", "Message", "\n\n    internal record Message;")]
    [Arguments("Internal", "Held", "\n\n    internal record Held;\n\n    public static class OnHeld;")]
    public async Task Should_Write_A_Missing_Request(string name, string type, string more)
    {
        AttributesInHostSource = true;
        var result = await ( await ReceivingServer() )
                          .WithCodeFix<ReceivedRequestCodeFix>()
                          .AddSources(Usings + $"namespace Sample.Host\n{{\n    {Host}\n    [Receives<{type}>]\n    internal static partial class LaunchEvents;{more}\n\n    {Context}\n}}" + "\n" + AttributeSources)
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result, settings => settings.UseDirectory(Path.Combine("snapshots", "diagnostics")).UseFileName($"LPAD4036.CodeFix.{name}"));
    }

    private async Task<TestProjectBuilder> ReceivingServer(string events = Events, Type[]? packages = null) =>
        Server(Mediator.Keryx, await CompileContracts(Mediator.Keryx, events, typeof(EventHostMetadata).Assembly, typeof(IEventPublisher).Assembly, typeof(EventReceiver).Assembly), withMinimalApi: false)
           .WithLanguageVersion(LanguageVersion.Preview)
           .WithGenerator<AzureServiceBusGenerator>()
           .WithGenerator<ServerSentEventsGenerator>()
           .WithGenerator<EventHostsGenerator>()
           .WithAnalyzer<EventHostAnalyzer>()
           .AddReferences(typeof(Rocket.Surgery.LaunchPad.Foundation.Problem).Assembly, typeof(EventHostMetadata).Assembly, typeof(IEventPublisher).Assembly, typeof(DbContext).Assembly, typeof(Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents.ServerSentEventsClients).Assembly, typeof(Rocket.Surgery.LaunchPad.AspNetCore.EventHostAuthorization).Assembly)
           .AddReferences([.. ( packages ?? [typeof(TopicServiceCollectionExtensions), typeof(SubscriptionServiceCollectionExtensions), typeof(OutboxServiceCollectionExtensions), typeof(InboxServiceCollectionExtensions), typeof(EventReceiver)] ).Select(type => type.Assembly)]);
}
