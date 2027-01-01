using System.Text.RegularExpressions;


using Microsoft.Build.Utilities.ProjectCreation;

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
    private const string ServerSentEvents = "Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents";
    private const string DocumentsAtBuild = "Microsoft.Extensions.ApiDescription.Server";
    private const string SignalR = "Rocket.Surgery.LaunchPad.Events.Producers.SignalR";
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
    // the push of the event host, and the event host says how many clients it has.
    [Test]
    public async Task Should_Trace_And_Count_Events_With_OpenTelemetry()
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
              push PadCleaned: Producer, in the caller's trace
                send PadCleaned: Client, in the caller's trace
            launchpad.events.clients {client}: 1
            """
        );
    }

    // Neither a database nor a namespace: what is sent from the outbox is proven by the tests of the packages themselves. This is that an
    // application gets there with the two libraries, for which the SDK adds the packages, a DbContext and an event host, and nothing
    // registered by hand.
    [Test]
    public async Task Should_Put_An_Event_In_The_Outbox_Of_The_Application()
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);
        const string serviceBus = "Azure.Messaging.ServiceBus";
        const string npgsql = "Npgsql.EntityFrameworkCore.PostgreSQL";
        var application = HostModelShape
                         .Project(HostModel.AspNetCore, targetFramework)
                         .ItemPackageReference(serviceBus, Repository.PackageVersion(serviceBus, targetFramework))
                         .ItemPackageReference(npgsql, Repository.PackageVersion(npgsql, targetFramework));
        tree.AddProject("app", HostModel.AspNetCore, application);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "app", "Program.cs"), OutboxApp, Cancellation);

        await tree.Build("app", Cancellation);
        var output = await tree.Run("app", Cancellation);

        await output.Trim().ReplaceLineEndings("\n").Should().BeEqualTo(
            """
            LaunchPadOutbox
            LaunchPadOutboxLease
            PadEvents PadCleaned {"pad":"39A"}
            """
        );
    }

    // The library knows the publisher and nothing of a transport. The application has an event host over one that pushes and one over Azure
    // Service Bus, and nothing of either knows the other.
    [Test]
    public async Task Should_Publish_From_A_Library_That_References_Only_The_Producers()
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);
        const string serviceBus = "Azure.Messaging.ServiceBus";
        const string sqlite = "Microsoft.EntityFrameworkCore.Sqlite";
        tree.AddProject(
            "cleaning",
            HostModel.None,
            HostModelShape.Project(HostModel.None, targetFramework)
                     .Property("RootNamespace", "Throwaway.Cleaning")
                     .ItemPackageReference("Rocket.Surgery.LaunchPad.Events.Producers", packed.Version)
        );
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "cleaning", "Program.cs"), Cleaning, Cancellation);

        var application = HostModelShape
                         .Project(HostModel.AspNetCore, targetFramework)
                         .ItemProjectReference("../cleaning/cleaning.csproj")
                         .ItemPackageReference(ServerSentEvents, packed.Version)
                         .ItemPackageReference(serviceBus, Repository.PackageVersion(serviceBus, targetFramework))
                         .ItemPackageReference(sqlite, Repository.PackageVersion(sqlite, targetFramework));
        tree.AddProject("app", HostModel.AspNetCore, application);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "app", "Program.cs"), CleaningApp, Cancellation);

        await tree.Build("app", Cancellation);
        var output = await tree.Run("app", Cancellation);

        await output.Trim().ReplaceLineEndings("\n").Should().BeEqualTo(
            """
            waits: PadQueue PadCleaned {"pad":"39A"}
            event: PadCleaned
            data: {"pad":"39A"}
            """
        );
        // It only sends, so nothing of what receives is in it, nor the mediator that would handle it.
        var assemblies = Directory.GetFiles(Path.Combine(tree.Directory, "app", "bin"), "*.dll", SearchOption.AllDirectories).Select(Path.GetFileNameWithoutExtension).ToArray();
        await assemblies.Should().Contain("Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework").And.Contain("Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus");
        await assemblies.Where(z => z!.Contains("Consumers", StringComparison.Ordinal) || z.StartsWith("Keryx", StringComparison.Ordinal)).Should().BeEmpty();
        await ( await tree.Property("app", "KeryxHost", Cancellation) ).Should().BeEmpty();
    }

    // LPAD5001's fixes, with the tools a developer uses. A design-time factory is without the joints, dotnet format applies them, and the
    // migration is then the one dotnet ef makes of the application itself once the factory is removed: with the outbox and the columns of a
    // domain primitive. While there is a factory, the database is the factory's, not the one a joint registered.
    [Test]
    public async Task Should_Have_What_The_Joints_Add_In_The_Migrations_Of_A_Design_Time_Factory_And_Without_One()
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);
        const string npgsql = "Npgsql.EntityFrameworkCore.PostgreSQL";
        const string design = "Microsoft.EntityFrameworkCore.Design";
        var application = HostModelShape
                         .Project(HostModel.AspNetCore, targetFramework)
                         .ItemPackageReference("Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus", packed.Version)
                         .ItemPackageReference("Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework", packed.Version)
                         .ItemPackageReference("Rocket.Surgery.LaunchPad.Primitives", packed.Version)
                         .ItemPackageReference(design, Repository.PackageVersion(design, targetFramework))
                         .ItemPackageReference(npgsql, Repository.PackageVersion(npgsql, targetFramework));
        tree.AddProject("app", HostModel.AspNetCore, application);
        var folder = Path.Combine(tree.Directory, "app");
        var factory = Path.Combine(folder, "PadContextFactory.cs");
        await File.WriteAllTextAsync(Path.Combine(folder, "Program.cs"), MigratedApp, Cancellation);
        await File.WriteAllTextAsync(factory, PadContextFactory, Cancellation);
        // In a folder of its own: a tool of a manifest is remembered for the whole machine, in a folder that goes with this tree.
        var tools = Path.Combine(tree.Directory, "tools");
        await DotnetCli.Run($"tool install dotnet-ef --version {Repository.PackageVersion(design, targetFramework)} --tool-path \"{tools}\"", tree.Directory, null, Cancellation);
        var ef = Directory.GetFiles(tools, "dotnet-ef.dll", SearchOption.AllDirectories).Single();

        await ( await tree.Build("app", Cancellation) ).Should().Contain("LPAD5001: PadContextFactory makes PadContext without the application's joints, so its migrations don't have the outbox of PadEvents and the mapping of its domain primitives; remove it");
        await DotnetCli.Run("format analyzers app/app.csproj --diagnostics LPAD5001 --severity warn --no-restore", tree.Directory, null, Cancellation);
        await ( await File.ReadAllTextAsync(factory, Cancellation) ).Should().Contain("new(new JointDbContextOptionsBuilder<PadContext>(args).UseNpgsql(");
        await ( await tree.Build("app", Cancellation) ).Should().NotContain("LPAD5001");
        var database = await Database();
        var migration = await Migration();
        File.Delete(factory);
        await tree.Build("app", Cancellation);

        await ( await Migration() ).Should().BeEqualTo(migration);
        await migration.Should().Contain("LaunchPadOutboxLease");
        await migration.Should().Contain("Name = table.Column<string>(type: \"character varying(40)\", maxLength: 40, nullable: false)");
        await database.Should().Contain("Database name: factory");
        await ( await Database() ).Should().Contain("Database name: joint");

        Task<string> Database() => DotnetCli.Run($"\"{ef}\" dbcontext info --no-build --project app", tree.Directory, null, Cancellation);

        // The migration and the snapshot of the model, without the time in the migration's name.
        async Task<string> Migration()
        {
            var migrations = Path.Combine(folder, "Migrations");
            await DotnetCli.Run($"\"{ef}\" migrations add Initial --no-build --project app", tree.Directory, null, Cancellation);
            var files = Directory.GetFiles(migrations).Where(file => !file.EndsWith(".Designer.cs", StringComparison.Ordinal)).Order(StringComparer.Ordinal);
            var text = string.Concat(await Task.WhenAll(files.Select(file => File.ReadAllTextAsync(file, Cancellation))));
            Directory.Delete(migrations, recursive: true);
            return Regex.Replace(text, @"\d{14}_Initial", "Initial");
        }
    }

    // The functions Azure Functions would run are those the worker's own generator finds, here in a package. The host itself (`func`) isn't
    // run: it needs a storage account. The application references the transport as well, as one does whose event hosts are those of another,
    // and so gets the AsyncAPI package. It only sends, and so has no mediator.
    [Test]
    public async Task Should_Send_The_Outbox_From_An_Azure_Functions_Timer()
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);

        var output = await RunFunctions(tree, FunctionsApp, "Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus", "Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions");

        await output.Should().BeEqualTo(
            """
            LaunchPadOutbox timerTrigger %LaunchPadOutboxSchedule%
            in the background: False
            sent
            """
        );
        await Directory.GetFiles(Path.Combine(tree.Directory, "app", "bin"), "*.dll", SearchOption.AllDirectories)
                       .Select(Path.GetFileName)
                       .Where(z => z!.Contains("Consumers", StringComparison.Ordinal) || z.StartsWith("Keryx", StringComparison.Ordinal))
                       .Should()
                       .BeEmpty();
    }

    // The same for the inbox, beside the function that sends: each is found in its own package.
    [Test]
    public async Task Should_Clean_The_Inbox_From_An_Azure_Functions_Timer()
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);

        var output = await RunFunctions(tree, CleaningFunctionsApp, "Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions", "Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions");

        await output.Should().BeEqualTo(
            """
            LaunchPadInbox timerTrigger %LaunchPadInboxSchedule%
            LaunchPadOutbox timerTrigger %LaunchPadOutboxSchedule%
            in the background: False
            cleaned
            """
        );
    }

    private async Task<string> RunFunctions(SdkTree tree, string program, params string[] packages)
    {
        const string worker = "Microsoft.Azure.Functions.Worker";
        var packed = await PackedSdk.Pack();
        var application = ProjectCreator
                         .Templates.SdkCsproj(sdk: "Azure.Functions.Sdk/1.1.0", targetFramework: targetFramework)
                         .Property("RootNamespace", HostPrograms.RootNamespace)
                         .ItemPackageReference(worker, Repository.PackageVersion(worker, targetFramework));
        foreach (var package in packages) application.ItemPackageReference(package, packed.Version);
        tree.AddProject("app", HostModel.None, application);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "app", "Program.cs"), program, Cancellation);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "app", "host.json"), """{ "version": "2.0" }""", Cancellation);

        await tree.Build("app", Cancellation);
        return ( await tree.Run("app", Cancellation) ).Trim().ReplaceLineEndings("\n");
    }

    // The library brings the event host, and the SDK the package that describes it; the application says nothing of either but the mapping. The build
    // runs the application to write the documents, so what makes it write both kinds has to reach the application through the library.
    [Test]
    public async Task Should_Describe_The_Events_In_AsyncApi_Documents_And_Write_Them_At_Build()
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);

        var library = HostModelShape
                     .Project(HostModel.None, targetFramework)
                     .Property("RootNamespace", "Throwaway.Pads")
                     .ItemInclude("FrameworkReference", "Microsoft.AspNetCore.App")
                     .ItemPackageReference(ServerSentEvents, packed.Version);
        tree.AddProject("pads", HostModel.None, library);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "pads", "Program.cs"), Pads, Cancellation);

        var application = HostModelShape
                         .Project(HostModel.AspNetCore, targetFramework)
                         .Property("OpenApiGenerateDocumentsOnBuild", "true")
                         .Property("OpenApiDocumentsDirectory", "documents")
                         .ItemProjectReference("../pads/pads.csproj")
                         .ItemPackageReference(DocumentsAtBuild, Repository.PackageVersion(DocumentsAtBuild, targetFramework));
        tree.AddProject("app", HostModel.AspNetCore, application);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "app", "Program.cs"), DescribedApp, Cancellation);

        await tree.Build("app", Cancellation);

        var documents = Path.Combine(tree.Directory, "app", "documents");
        await Directory.GetFiles(documents).Select(Path.GetFileName).Should().BeEquivalentTo(["app.json", "app_internal.json"]);
        await ( await File.ReadAllTextAsync(Path.Combine(documents, "app.json"), Cancellation) ).Should().Contain("\"openapi\"");
        var written = await File.ReadAllTextAsync(Path.Combine(documents, "app_internal.json"), Cancellation);
        await written.Should().Contain("\"asyncapi\": \"3.1.0\"");
        await written.Should().Contain("\"PadCleaned\"");

        var output = await tree.Run("app", "print", Cancellation);

        await output.Trim().ReplaceLineEndings("\n").Should().BeEqualTo(
            """
            /openapi/v1.json: openapi, without the event host
            /asyncapi/internal.json: asyncapi, with the event host
            the viewer lists "internal events"
            """
        );
    }

    private const string Cleaning = """
        using System.Threading.Tasks;
        using Rocket.Surgery.LaunchPad.Events;

        namespace Throwaway.Cleaning;

        // Has it in the JSON context the application gets.
        [Event]
        public partial record PadCleaned(string Pad);

        public sealed class Cleaner(IEventPublisher events)
        {
            public ValueTask Clean(string pad) => events.PublishAsync(new PadCleaned(pad));
        }
        """;

    // The outbox is not sent, so that the event is still in it. The client gets what the application pushes after it has saved.
    private const string CleaningApp = """
        #nullable enable
        using System;
        using System.IO;
        using System.Linq;
        using System.Net.Http;
        using System.Text;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.EntityFrameworkCore;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Logging;
        using Rocket.Surgery.LaunchPad.Events;
        using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
        using Throwaway;
        using Throwaway.Cleaning;

        var builder = WebApplication.CreateBuilder(args);
        builder.Logging.ClearProviders();
        builder.Services.AddScoped<Cleaner>();
        builder.Services.AddDbContext<PadContext>(options => options.UseSqlite("Data Source=pads.db"));
        builder.Services.Configure<OutboxOptions>(options => options.SendInBackground = false);
        builder.Services.Configure<AzureServiceBusOptions>(options => options.ConnectionString = "Endpoint=sb://nowhere.invalid;SharedAccessKeyName=none;SharedAccessKey=none");
        await using var app = await builder.ConfigureDovetail();
        await using (var scope = app.Services.CreateAsyncScope()) await scope.ServiceProvider.GetRequiredService<PadContext>().Database.EnsureCreatedAsync();
        app.Urls.Add("http://127.0.0.1:0");
        app.MapPadScreen();
        await app.StartAsync();

        using (var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()), Timeout = TimeSpan.FromSeconds(30) })
        using (var reader = new StreamReader(await client.GetStreamAsync("/events/pad-screen")))
        {
            await using var scope = app.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<Cleaner>().Clean("39A");
            var context = scope.ServiceProvider.GetRequiredService<PadContext>();
            await context.SaveChangesAsync();
            await app.Services.GetRequiredService<IEventPusher>().PushAsync(new PadCleaned("39A"));
            foreach (var row in await context.Set<OutboxMessage>().AsNoTracking().ToListAsync())
            {
                Console.WriteLine($"waits: {row.EventHost} {row.EventName} {Encoding.UTF8.GetString(row.Content)}");
            }

            while (await reader.ReadLineAsync() is { } line)
            {
                if (line.StartsWith("event: ") || line.StartsWith("data: ")) Console.WriteLine(line);
                if (line.StartsWith("data: ")) break;
            }
        }

        await app.StopAsync();

        public sealed class PadContext(DbContextOptions<PadContext> options) : DbContext(options);

        [EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true)]
        [Sends<PadCleaned>]
        public static partial class PadScreen;

        [EventHost(EventTransport.AzureServiceBus)]
        [Sends<PadCleaned>]
        public static partial class PadQueue;
        """;

    private const string OutboxApp = """
        #nullable enable
        using System;
        using System.Linq;
        using System.Text;
        using System.Text.Json.Serialization;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.EntityFrameworkCore;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Logging;
        using Rocket.Surgery.LaunchPad.Events;
        using Rocket.Surgery.LaunchPad.Foundation;
        using Throwaway;

        var builder = WebApplication.CreateBuilder(args);
        builder.Logging.ClearProviders();
        builder.Services.AddJsonTypeInfoResolver(AppJson.Default);
        builder.Services.AddDbContext<PadContext>(options => options.UseNpgsql("Host=nowhere.invalid"));
        await using var app = await builder.ConfigureDovetail();
        await using var scope = app.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<PadContext>();
        await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new PadCleaned("39A"));

        foreach (var table in context.Model.GetEntityTypes().Select(z => z.GetTableName()).Order()) Console.WriteLine(table);
        foreach (var row in context.ChangeTracker.Entries<OutboxMessage>().Select(z => z.Entity))
        {
            Console.WriteLine($"{row.EventHost} {row.EventName} {Encoding.UTF8.GetString(row.Content)}");
        }

        public sealed class PadContext(DbContextOptions<PadContext> options) : DbContext(options);

        [Event]
        public partial record PadCleaned(string Pad);

        [JsonSerializable(typeof(PadCleaned))]
        internal sealed partial class AppJson : JsonSerializerContext;

        [EventHost(EventTransport.AzureServiceBus)]
        [Sends<PadCleaned>]
        public static partial class PadEvents;
        """;

    // The joint registers the DbContext, as a library's may, and says so when it runs under another name than the application's.
    private const string MigratedApp = """
        #nullable enable
        using System;
        using Joinery.Dovetail;
        using Joinery.Dovetail.Attributes;
        using Joinery.Dovetail.Joints;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.EntityFrameworkCore;
        using Microsoft.Extensions.DependencyInjection;
        using Rocket.Surgery.LaunchPad.Events;
        using Rocket.Surgery.LaunchPad.Primitives;
        using Throwaway;

        var builder = WebApplication.CreateBuilder(args);
        await using var app = await builder.ConfigureDovetail();
        await app.RunAsync();

        namespace Throwaway
        {
            [StrongId<Guid>]
            public readonly partial record struct PadId;

            [StringPrimitive, MaxLength(40), Trim]
            public sealed partial record PadName;

            public sealed class Pad
            {
                public PadId Id { get; init; }
                public required PadName Name { get; init; }
            }

            public sealed class PadContext(DbContextOptions<PadContext> options) : DbContext(options)
            {
                public DbSet<Pad> Pads => Set<Pad>();
            }

            [Event]
            public partial record PadCleaned(string Pad);

            [EventHost(EventTransport.AzureServiceBus)]
            [Sends<PadCleaned>]
            public static partial class PadEvents;

            [DovetailExport]
            internal sealed class PadJoint : IServiceJoint
            {
                public void Register(IDovetailContext context, IServiceCollection services)
                {
                    if (context.Environment.ApplicationName != "app") throw new InvalidOperationException(context.Environment.ApplicationName);
                    services.AddDbContext<PadContext>(options => options.UseNpgsql("Host=nowhere.invalid;Database=joint"));
                }
            }
        }
        """;

    private const string PadContextFactory = """
        #nullable enable
        using Microsoft.EntityFrameworkCore;
        using Microsoft.EntityFrameworkCore.Design;

        namespace Throwaway;

        public sealed class PadContextFactory : IDesignTimeDbContextFactory<PadContext>
        {
            public PadContext CreateDbContext(string[] args) =>
                new(new DbContextOptionsBuilder<PadContext>().UseNpgsql("Host=nowhere.invalid;Database=factory").Options);
        }
        """;

    private const string FunctionsApp = """
        #nullable enable
        using System;
        using System.Linq;
        using System.Text.Json;
        using System.Threading;
        using System.Threading.Tasks;
        using Microsoft.Azure.Functions.Worker;
        using Microsoft.Azure.Functions.Worker.Builder;
        using Microsoft.Azure.Functions.Worker.Core.FunctionMetadata;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.DependencyInjection.Extensions;
        using Microsoft.Extensions.Hosting;
        using Microsoft.Extensions.Logging;
        using Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions;
        using Rocket.Surgery.LaunchPad.Events;
        using Throwaway;

        var builder = FunctionsApplication.CreateBuilder(args);
        builder.Logging.ClearProviders();
        builder.Services.TryAddOutbox("launches", _ => throw new InvalidOperationException("It is never asked for"));
        builder.Services.RemoveAll<IOutboxSender>().AddSingleton<IOutboxSender, Outbox>();
        using var host = await builder.ConfigureDovetail();
        foreach (var function in await host.Services.GetRequiredService<IFunctionMetadataProvider>().GetFunctionMetadataAsync(AppContext.BaseDirectory))
        {
            var trigger = JsonDocument.Parse(function.RawBindings!.Single()).RootElement;
            Console.WriteLine($"{function.Name} {trigger.GetProperty("type")} {trigger.GetProperty("schedule")}");
        }

        Console.WriteLine($"in the background: {builder.Services.Any(z => !z.IsKeyedService && z.ImplementationType?.Name.StartsWith("Outbox") == true && z.ServiceType == typeof(IHostedService))}");
        await ActivatorUtilities.CreateInstance<OutboxTimer>(host.Services).RunAsync(new TimerInfo(), CancellationToken.None);

        internal sealed class Outbox : IOutboxSender
        {
            string IOutboxSender.Outbox => "test";

            public Task VerifyAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public Task<TimeSpan> SendBatchAsync(CancellationToken cancellationToken) => Task.FromResult(TimeSpan.Zero);

            public Task SendAllAsync(CancellationToken cancellationToken)
            {
                Console.WriteLine("sent");
                return Task.CompletedTask;
            }

            public Task ReleaseAsync() => Task.CompletedTask;
        }
        """;

    private const string CleaningFunctionsApp = """
        #nullable enable
        using System;
        using System.Linq;
        using System.Text.Json;
        using System.Threading;
        using System.Threading.Tasks;
        using Microsoft.Azure.Functions.Worker;
        using Microsoft.Azure.Functions.Worker.Builder;
        using Microsoft.Azure.Functions.Worker.Core.FunctionMetadata;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Hosting;
        using Microsoft.Extensions.Logging;
        using Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions;
        using Rocket.Surgery.LaunchPad.Events;
        using Throwaway;

        var builder = FunctionsApplication.CreateBuilder(args);
        builder.Logging.ClearProviders();
        builder.Services.TryAddInbox("test", _ => new Inbox());
        using var host = await builder.ConfigureDovetail();
        foreach (var function in (await host.Services.GetRequiredService<IFunctionMetadataProvider>().GetFunctionMetadataAsync(AppContext.BaseDirectory)).OrderBy(z => z.Name, StringComparer.Ordinal))
        {
            var trigger = JsonDocument.Parse(function.RawBindings!.Single()).RootElement;
            Console.WriteLine($"{function.Name} {trigger.GetProperty("type")} {trigger.GetProperty("schedule")}");
        }

        Console.WriteLine($"in the background: {builder.Services.Any(z => !z.IsKeyedService && z.ImplementationType?.Name.StartsWith("Inbox") == true && z.ServiceType == typeof(IHostedService))}");
        await ActivatorUtilities.CreateInstance<InboxTimer>(host.Services).RunAsync(new TimerInfo(), CancellationToken.None);

        internal sealed class Inbox : IInboxStore
        {
            public Task VerifyAsync(CancellationToken cancellationToken) => Task.CompletedTask;

            public Task<int> DeleteAsync(TimeSpan retention, int count, CancellationToken cancellationToken)
            {
                Console.WriteLine("cleaned");
                return Task.FromResult(0);
            }

            public Task<InboxContents> MeasureAsync(int most, CancellationToken cancellationToken) => throw new InvalidOperationException("Nothing listens to the metrics");
        }
        """;

    private const string DescribedApp = """
        #nullable enable
        using System;
        using System.Linq;
        using System.Net.Http;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.AspNetCore.Http;
        using Microsoft.Extensions.Logging;
        using Throwaway;
        using Throwaway.Pads;

        var builder = WebApplication.CreateBuilder(args);
        builder.Logging.ClearProviders();
        await using var app = await builder.ConfigureDovetail();
        app.MapPadEvents();
        app.MapGet("/pads", () => Results.Ok());
        // The build runs the application up to here, and starts it itself.
        if (args is not ["print"])
        {
            await app.RunAsync();
            return;
        }

        app.Urls.Add("http://127.0.0.1:0");
        await app.StartAsync();
        using (var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) })
        {
            foreach (var path in new[] { "/openapi/v1.json", "/asyncapi/internal.json" })
            {
                var document = await client.GetStringAsync(path);
                var kind = document.Contains("\"asyncapi\"") ? "asyncapi" : "openapi";
                Console.WriteLine($"{path}: {kind}, {(document.Contains("/events/pad") ? "with" : "without")} the event host");
            }

            if ((await client.GetStringAsync("/scalar/")).Contains("internal events")) Console.WriteLine("the viewer lists \"internal events\"");
        }

        await app.StopAsync();
        """;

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
        using OpenTelemetry.Metrics;
        using OpenTelemetry.Trace;
        using Rocket.Surgery.LaunchPad.Events;
        using Throwaway;

        const string Trace = "0af7651916cd43dd8448eb211c80319c";
        var spans = new Collector();
        var measured = new BaseExportingMetricReader(new Measured());
        var builder = WebApplication.CreateBuilder(args);
        builder.Logging.ClearProviders();
        builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJson.Default));
        builder.Services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddProcessor(spans));
        builder.Services.ConfigureOpenTelemetryMeterProvider(metrics => metrics.AddReader(measured));
        await using var app = await builder.ConfigureDovetail();
        app.Urls.Add("http://127.0.0.1:0");
        app.MapPadEvents();
        app.MapPost("/launch", async (HttpContext context) =>
        {
            await context.RequestServices.GetRequiredService<IEventPusher>().PushAsync(new PadCleaned("39A"));
        });
        await app.StartAsync();

        using var browser = new HttpClient();
        await using var stream = await browser.GetStreamAsync(new Uri(new Uri(app.Urls.First()), "/events/pad"));

        // An invoker adds no trace headers of its own.
        using (var client = new HttpMessageInvoker(new SocketsHttpHandler { ActivityHeadersPropagator = null }))
        using (var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(app.Urls.First()), "/launch")))
        {
            request.Headers.Add("traceparent", $"00-{Trace}-b7ad6b7169203331-01");
            (await client.SendAsync(request, CancellationToken.None)).EnsureSuccessStatusCode();
        }

        Measured.IsOn = true;
        measured.Collect();
        Measured.IsOn = false;
        await stream.DisposeAsync();
        await app.StopAsync();
        Print("b7ad6b7169203331", "");
        Console.WriteLine(string.Join(Environment.NewLine, Measured.Lines));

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

        internal sealed class Measured : BaseExporter<Metric>
        {
            public static bool IsOn { get; set; }
            public static ConcurrentQueue<string> Lines { get; } = new();

            public override ExportResult Export(in Batch<Metric> batch)
            {
                if (!IsOn) return ExportResult.Success;
                foreach (var metric in batch)
                {
                    if (metric.MeterName != EventsInstrumentation.Name) continue;
                    foreach (ref readonly var point in metric.GetMetricPoints()) Lines.Enqueue($"{metric.Name} {metric.Unit}: {point.GetSumLong()}");
                }

                return ExportResult.Success;
            }
        }

        [Event]
        public partial record PadCleaned(string Pad);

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
        using Microsoft.AspNetCore.SignalR;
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
            // The hub has the client only after it answers the handshake, and before it answers a call, here with the error that there is no such method.
            try { await client.InvokeAsync("None"); }
            catch (HubException) { }
            await app.Services.GetRequiredService<IEventPusher>().PushAsync({{Launched}});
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

        [Event]
        public partial record PadCleaned(string Pad);

        [EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true)]
        [Sends<PadCleaned>]
        public static partial class PadEvents;
        """;

    private const string Contracts = """
        using System;
        using Rocket.Surgery.LaunchPad.Events;

        namespace Throwaway.Contracts;

        [Event(Name = "rocket.launched")]
        public partial record RocketLaunched(Guid RocketId, LaunchWindow Window);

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
            await app.Services.GetRequiredService<IEventPusher>().PushAsync({{@event}});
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
