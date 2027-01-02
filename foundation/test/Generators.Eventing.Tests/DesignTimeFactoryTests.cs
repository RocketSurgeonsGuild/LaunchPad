using System.Globalization;

using Joinery.Dovetail.Attributes;
using Joinery.Dovetail.Joints;

using Microsoft.CodeAnalysis.CSharp;
using Microsoft.EntityFrameworkCore;

using Rocket.Surgery.Extensions.Testing.SourceGenerators;
using Rocket.Surgery.LaunchPad.Analyzers.Eventing;
using Rocket.Surgery.LaunchPad.Analyzers.Eventing.EntityFramework;
using Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;
using Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

namespace Generators.Eventing.Tests;

/// <summary>
///     LPAD5001 for the outbox of an event host: an <c>IDesignTimeDbContextFactory</c> makes the DbContext without the joints, so either it applies
///     them or the context adds the outbox to its model itself, or the next migration drops the tables. <see cref="DesignTimeFactoryFixTests" />
///     has the fixes in an application.
/// </summary>
public class DesignTimeFactoryTests() : EventHostTest()
{
    private const string Host = "[EventHost(EventTransport.AzureServiceBus)] [Sends<RocketLaunched>] public static partial class LaunchEvents;";
    private const string Factory = "public class LaunchContextFactory : IDesignTimeDbContextFactory<LaunchContext> { public LaunchContext CreateDbContext(string[] args) => new(); }";
    private const string Context = "public class LaunchContext : DbContext;";

    [Test]
    [Arguments("Factory", $"{Host} {Context} {Factory}")]
    // A base class of the application's own, and one that says nothing about the outbox.
    [Arguments("BaseFactory", $"{Host} public class LaunchContext : DbContext {{ protected override void OnModelCreating(ModelBuilder model) {{ model.HasAnnotation(\"Launch\", 1); base.OnModelCreating(model); }} }} public abstract class Base<T> : IDesignTimeDbContextFactory<T> where T : DbContext, new() {{ public T CreateDbContext(string[] args) => new(); }} public class LaunchContextFactory : Base<LaunchContext>;")]
    public async Task Should_Report(string name, string source)
    {
        var result = await ( await Server() ).AddSources(Source(source)).Build().GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result, settings => settings.UseDirectory(Path.Combine("snapshots", "diagnostics")).UseFileName($"LPAD5001.{name}"));
    }

    [Test]
    // The call, wherever OnModelCreating reaches it.
    [Arguments($"{Host} {Factory} public class LaunchContext : DbContext {{ protected override void OnModelCreating(ModelBuilder model) => model.HasAnnotation(\"Launch\", 1).AddLaunchPadEvents(); }}")]
    [Arguments($"{Host} {Factory} public class LaunchContext : DbContext {{ protected override void OnModelCreating(ModelBuilder model) => OutboxModelBuilderExtensions.AddLaunchPadEvents(model); }}")]
    [Arguments($"{Host} {Factory} public class LaunchContext : DbContext {{ protected override void OnModelCreating(ModelBuilder model) => model.AddTables(); }} public static class Tables {{ public static void AddTables(this ModelBuilder model) {{ model.AddTables(); model.AddLaunchPadEvents(); }} }}")]
    [Arguments($"{Host} {Factory} public abstract class Base : DbContext {{ protected override void OnModelCreating(ModelBuilder model) => model.AddLaunchPadEvents(); }} public class LaunchContext : Base;")]
    [Arguments($"{Host} {Factory} public abstract class Base : DbContext {{ protected override void OnModelCreating(ModelBuilder model) => model.AddLaunchPadEvents(); }} public class LaunchContext : Base {{ protected override void OnModelCreating(ModelBuilder model) => base.OnModelCreating(model); }}")]
    // The options builder that applies the joints, wherever the factory reaches it.
    [Arguments($"{Host} {Context} public class LaunchContextFactory : IDesignTimeDbContextFactory<LaunchContext> {{ public LaunchContext CreateDbContext(string[] args) {{ new JointDbContextOptionsBuilder<LaunchContext>(args).EnableDetailedErrors(); return new(); }} }}")]
    [Arguments($"{Host} {Context} public class LaunchContextFactory : IDesignTimeDbContextFactory<LaunchContext> {{ LaunchContext IDesignTimeDbContextFactory<LaunchContext>.CreateDbContext(string[] args) {{ Options(args); return new(); }} private static DbContextOptions Options(string[] args) {{ JointDbContextOptionsBuilder<LaunchContext> options = new(args); return options.Options; }} }}")]
    [Arguments($"{Host} {Context} public abstract class Base<T> : IDesignTimeDbContextFactory<T> where T : DbContext, new() {{ public T CreateDbContext(string[] args) {{ new JointDbContextOptionsBuilder<T>(args).EnableDetailedErrors(); return new(); }} }} public class LaunchContextFactory : Base<LaunchContext>;")]
    // No factory, one Entity Framework Core's tools can't make, one of another DbContext, and no host that has an outbox.
    [Arguments($"{Host} {Context}")]
    [Arguments($"{Host} {Context} public abstract class LaunchContextFactory : IDesignTimeDbContextFactory<LaunchContext> {{ public abstract LaunchContext CreateDbContext(string[] args); }}")]
    [Arguments($"[EventHost(EventTransport.AzureServiceBus, DbContext = typeof(CrewContext))] [Sends<RocketLaunched>] public static partial class LaunchEvents; public class CrewContext : DbContext; {Context} {Factory}")]
    [Arguments($"[EventHost(EventTransport.ServerSentEvents)] [Sends<RocketLaunched>] public static partial class LaunchEvents; {Context} {Factory}")]
    public async Task Should_Not_Report(string source)
    {
        var result = await ( await Server() ).AddSources(Source(source)).Build().GenerateAsync(TestContext.CancellationToken);

        await Ids(result).Should().BeEmpty();
    }

    // What a host sends goes through an outbox, and what it receives through an inbox unless that is off. What is wrong with the events it
    // receives is reported all the same.
    [Test]
    [Arguments("[Receives<RocketLaunched>]", true, new[] { "LPAD5001" }, true, "the inbox")]
    [Arguments("[Receives<RocketLaunched>]", true, new string[0], false)]
    [Arguments("[Receives<RocketLaunched>]", false, new[] { "LPAD4036" }, false)]
    [Arguments("[Sends<RocketLaunched>] [Receives<RocketLaunched>]", true, new[] { "LPAD5001" }, true, "the outbox and the inbox")]
    [Arguments("[Sends<RocketLaunched>] [Receives<RocketLaunched>]", true, new[] { "LPAD5001" }, false, "the outbox")]
    [Arguments("[Sends<RocketLaunched>] [Receives<RocketLaunched>]", false, new[] { "LPAD5001", "LPAD4036" }, true, "the outbox and the inbox")]
    public async Task Should_Report_What_A_Host_Keeps_Its_Events_In(string listings, bool request, string[] expected, bool inbox, string? tables = null)
    {
        var handled = request ? "public static class OnLaunched { public sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event); }" : "";
        var result = await ( await Server() )
                          .AddReferences(typeof(Rocket.Surgery.LaunchPad.Events.EventReceiver).Assembly)
                          .AddSources(Source($"[EventHost(EventTransport.AzureServiceBus, Subscription = \"crew\", Inbox = {( inbox ? "true" : "false" )})] {listings} public static partial class LaunchEvents; {handled} {Context} {Factory}"))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Ids(result).Should().BeEquivalentTo(expected);
        if (tables is { })
        {
            await result.AnalyzerResults.Values.SelectMany(r => r.Diagnostics).Single(d => d.Id == "LPAD5001").GetMessage(CultureInfo.InvariantCulture)
                        .Should().Contain($"don't have {tables} of LaunchEvents;");
        }
    }

    // Each call adds its own tables. With several hosts on one DbContext those of all of them count, and each is named once.
    [Test]
    [Arguments("[Receives<RocketLaunched>]", "AddLaunchPadInbox", null)]
    [Arguments("[Receives<RocketLaunched>]", "AddLaunchPadEvents", "the inbox of LaunchEvents")]
    [Arguments("[Sends<RocketLaunched>] [Receives<RocketLaunched>]", "AddLaunchPadEvents().AddLaunchPadInbox", null)]
    [Arguments("[Sends<RocketLaunched>] [Receives<RocketLaunched>]", "AddLaunchPadInbox", "the outbox of LaunchEvents")]
    [Arguments("[Sends<RocketLaunched>] [Receives<RocketLaunched>]", "AddLaunchPadEvents", "the inbox of LaunchEvents")]
    [Arguments("[Sends<RocketLaunched>] [Receives<RocketLaunched>]", "HasAnnotation(\"Launch\", 1).GetType", "the outbox and the inbox of LaunchEvents")]
    [Arguments("[Sends<RocketLaunched>]", "AddLaunchPadInbox", "the outbox of LaunchEvents")]
    [Arguments("[Receives<RocketLaunched>]", "GetType", "the outbox of ControlEvents and the inbox of LaunchEvents", "[EventHost(EventTransport.AzureServiceBus)] [Sends<RocketLaunched>] public static partial class ControlEvents;")]
    [Arguments("[Receives<RocketLaunched>]", "AddLaunchPadEvents", "the inbox of LaunchEvents", "[EventHost(EventTransport.AzureServiceBus)] [Sends<RocketLaunched>] public static partial class ControlEvents;")]
    public async Task Should_Want_What_The_Hosts_Have(string listings, string call, string? leftOut, string other = "")
    {
        var context = $"public class LaunchContext : DbContext {{ protected override void OnModelCreating(ModelBuilder model) => model.{call}(); }}";
        var result = await ( await Server() )
                          .AddReferences(typeof(Rocket.Surgery.LaunchPad.Events.EventReceiver).Assembly)
                          .AddSources(Source($"using Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework; {other} [EventHost(EventTransport.AzureServiceBus, Subscription = \"crew\")] {listings} public static partial class LaunchEvents; public static class OnLaunched {{ public sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event); }} {context} {Factory}"))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        var messages = result.AnalyzerResults.Values.SelectMany(r => r.Diagnostics).Where(d => d.Id == "LPAD5001").Select(d => d.GetMessage(CultureInfo.InvariantCulture));
        if (leftOut is null) await messages.Should().BeEmpty();
        else await messages.Single().Should().Contain($"don't have {leftOut};");
    }

    // The DbContext and its factory are in a library, whose own build knows of no event host. What its OnModelCreating does can't be read, but
    // one that calls AddLaunchPadEvents references the package.
    [Test]
    [Arguments("public class LaunchContext : DbContext;", "", true)]
    [Arguments("public class LaunchContext : DbContext { protected override void OnModelCreating(ModelBuilder model) => model.AddLaunchPadEvents(); }", "", false)]
    [Arguments("public class LaunchContext : DbContext;", Factory, true)]
    public async Task Should_Report_A_Host_Whose_Library_Has_The_Factory(string context, string factory, bool reported)
    {
        var library = LibraryUsings + Events.Replace("#nullable enable", "", StringComparison.Ordinal) + $"\nnamespace Sample.Contracts {{ {context} {( factory.Length == 0 ? Factory : "" )} }}";
        var result = await ( await Server(library) )
                          .AddSources(Source($"{Host} {factory}"))
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await Ids(result).Should().BeEquivalentTo(reported ? ["LPAD5001"] : Array.Empty<string>());
    }

    // In a library, whose factory can't apply the joints of an application.
    [Test]
    [Arguments("NoBody", "public class LaunchContext : DbContext;")]
    [Arguments("NoOnModelCreating", "public class LaunchContext : DbContext\n    {\n        public DbSet<Launch> Launches => Set<Launch>();\n    }")]
    [Arguments("Body", "public class LaunchContext : DbContext\n    {\n        // The launches.\n        protected override void OnModelCreating(ModelBuilder builder)\n        {\n            base.OnModelCreating(builder);\n            builder.Entity<Launch>();\n        }\n    }")]
    [Arguments("Expression", "public class LaunchContext : DbContext\n    {\n        protected override void OnModelCreating(ModelBuilder builder) => builder.Entity<Launch>();\n    }")]
    public async Task Should_Add_The_Call(string name, string context)
    {
        AttributesInHostSource = true;
        var source = Usings + $$"""
            using Microsoft.EntityFrameworkCore;
            using Microsoft.EntityFrameworkCore.Design;

            namespace Sample.Host
            {
                public class Launch { public int Id { get; set; } }

                {{context}}

                {{Host}}
                {{Factory}}
            }
            """;
        var result = await ( await Server() ).WithCodeFix<AddOutboxToModelCodeFix>()
                                             .AddSources(source + "\n" + AttributeSources)
                                             .Build()
                                             .GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result, settings => settings.UseDirectory(Path.Combine("snapshots", "diagnostics")).UseFileName($"LPAD5001.CodeFix.{name}"));
    }

    // A library without an event host has no tables to add, so there is nothing to call in the DbContext for what its joint configures.
    [Test]
    public async Task Should_Only_Want_The_Joints_In_A_Library_Without_An_Event_Host()
    {
        var result = await ( await Server() )
                          .WithCodeFix<AddOutboxToModelCodeFix>()
                          .AddReferences(typeof(IServiceJoint).Assembly, typeof(DovetailExportAttribute).Assembly)
                          .AddSources(
                               Usings + $$"""
                               using Joinery.Dovetail;
                               using Joinery.Dovetail.Attributes;
                               using Joinery.Dovetail.Joints;
                               using Microsoft.EntityFrameworkCore;
                               using Microsoft.EntityFrameworkCore.Design;
                               using Microsoft.Extensions.DependencyInjection;

                               namespace Sample.Host
                               {
                                   public class LaunchContext : DbContext;
                                   {{Factory}}

                                   [DovetailExport]
                                   public class LaunchJoint : IServiceJoint
                                   {
                                       public void Register(IDovetailContext context, IServiceCollection services) => services.ConfigureDbContext<LaunchContext>(options => options.EnableDetailedErrors());
                                   }
                               }
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);

        await result.AnalyzerResults.Values.SelectMany(r => r.Diagnostics).Where(d => d.Id == "LPAD5001").Select(d => d.GetMessage(CultureInfo.InvariantCulture)).Single().Should().BeEqualTo(
            "LaunchContextFactory makes LaunchContext without the application's joints, so its migrations don't have what LaunchJoint configures; have a factory in the application apply the joints"
        );
    }

    // A host that receives has an inbox, whose call is in another package than that of the outbox.
    [Test]
    [Arguments("Inbox", "")]
    [Arguments("Both", "[Sends<RocketLaunched>] ")]
    public async Task Should_Add_The_Call_For_The_Inbox(string name, string sends)
    {
        AttributesInHostSource = true;
        var source = Usings + $$"""
            using Microsoft.EntityFrameworkCore;
            using Microsoft.EntityFrameworkCore.Design;

            namespace Sample.Host
            {
                public class LaunchContext : DbContext;

                [EventHost(EventTransport.AzureServiceBus, Subscription = "crew")] {{sends}}[Receives<RocketLaunched>] public static partial class LaunchEvents;
                public static class OnLaunched { public sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event); }
                public class LaunchContextFactory : IDesignTimeDbContextFactory<LaunchContext> { public LaunchContext CreateDbContext(string[] args) => new(); }
            }
            """;
        var result = await ( await Server() ).WithCodeFix<AddOutboxToModelCodeFix>()
                                             .AddReferences(typeof(Rocket.Surgery.LaunchPad.Events.EventReceiver).Assembly)
                                             .AddSources(source + "\n" + AttributeSources)
                                             .Build()
                                             .GenerateAsync(TestContext.CancellationToken);

        await VerifyDiagnostics(result, settings => settings.UseDirectory(Path.Combine("snapshots", "diagnostics")).UseFileName($"LPAD5001.CodeFix.{name}"));
    }

    private const string LibraryUsings = """
        #nullable enable
        using Microsoft.EntityFrameworkCore;
        using Microsoft.EntityFrameworkCore.Design;
        using Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

        """;

    private static string Source(string source) =>
        Usings + $$"""
        using Microsoft.EntityFrameworkCore;
        using Microsoft.EntityFrameworkCore.Design;
        using Rocket.Surgery.LaunchPad.EntityFramework;
        using Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

        {{JointBuilder}}

        namespace Sample.Host { {{source}} }
        """;

    // The shape of the template Foundation writes into an application, which Events.AzureServiceBus.Tests and Sdk.Tests run.
    private const string JointBuilder = "namespace Rocket.Surgery.LaunchPad.EntityFramework { internal sealed class JointDbContextOptionsBuilder<TContext>(string[] args) : DbContextOptionsBuilder<TContext> where TContext : DbContext { public string[] Args => args; } }";

    private static IEnumerable<string> Ids(GeneratorTestResults result) => result.AnalyzerResults.Values.SelectMany(r => r.Diagnostics).Select(d => d.Id).Distinct();

    private async Task<TestProjectBuilder> Server(string events = Events) =>
        Server(await CompileContracts(events, typeof(DbContext).Assembly, typeof(OutboxModelBuilderExtensions).Assembly), withMinimalApi: false)
           .WithLanguageVersion(LanguageVersion.Preview)
           .WithGenerator<AzureServiceBusGenerator>()
           .WithGenerator<ServerSentEventsGenerator>()
           .WithGenerator<EventHostsGenerator>()
           .WithAnalyzer<EventHostAnalyzer>()
           .WithAnalyzer<DesignTimeFactoryAnalyzer>()
           .AddReferences(typeof(Rocket.Surgery.LaunchPad.Foundation.IProblemDetailsData).Assembly, typeof(Rocket.Surgery.LaunchPad.Events.EventHostMetadata).Assembly, typeof(Rocket.Surgery.LaunchPad.Events.IEventPublisher).Assembly, typeof(DbContext).Assembly)
           .AddReferences(typeof(Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents.ServerSentEventsClients).Assembly, typeof(Rocket.Surgery.LaunchPad.AspNetCore.EventHostAuthorization).Assembly, typeof(SenderServiceCollectionExtensions).Assembly, typeof(SubscriptionServiceCollectionExtensions).Assembly, typeof(OutboxModelBuilderExtensions).Assembly)
           .AddReferences(typeof(OutboxServiceCollectionExtensions).Assembly, typeof(InboxServiceCollectionExtensions).Assembly);
}
