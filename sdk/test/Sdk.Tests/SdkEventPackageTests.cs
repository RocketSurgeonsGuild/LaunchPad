using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Xml.Linq;

using Azure.Messaging.ServiceBus;

using Events.AzureServiceBus.Tests.Broker;

using Sdk.Tests.Scaffolding;

namespace Sdk.Tests;

/// <summary>
///     What the SDK adds for events (sdk/src/LaunchPad/Sdk/Rocket.Surgery.LaunchPad.Detection.Events.targets): the Azure Service Bus package
///     to an ASP.NET Core application that references <c>Azure.Messaging.ServiceBus</c>, its outbox beside a provider of Entity
///     Framework Core, what receives beside Keryx, and the AsyncAPI documents for an event transport. <see cref="SdkEventTests" /> proves what the packages do in an application; here are those the documents were not made
///     for first, which get them all the same: a library, a worker and a native AOT application.
/// </summary>
/// <param name="targetFramework">The target framework of the throwaway projects.</param>
[TargetFrameworks]
public class SdkEventPackageTests(string targetFramework)
{
    private const string AsyncApi = "Rocket.Surgery.LaunchPad.Events.AsyncApi";
    private const string AzureServiceBus = "Rocket.Surgery.LaunchPad.Events.AzureServiceBus";
    private const string Topics = "Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus";
    private const string Subscriptions = "Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus";
    private const string AzureFunctions = "Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions";
    private const string Outbox = "Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework";
    private const string Inbox = "Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework";
    private const string Shared = "Rocket.Surgery.LaunchPad.Events.EntityFramework";
    private const string Receiving = "Rocket.Surgery.LaunchPad.Events.Consumers";
    private const string ServerSentEvents = "Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents";
    private const string SignalR = "Rocket.Surgery.LaunchPad.Events.Producers.SignalR";
    private const string ServiceBus = "Azure.Messaging.ServiceBus";
    private const string Npgsql = "Npgsql.EntityFrameworkCore.PostgreSQL";
    private const string SqlServer = "Microsoft.EntityFrameworkCore.SqlServer";
    private const string Sqlite = "Microsoft.EntityFrameworkCore.Sqlite";
    private const string Keryx = "Keryx";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    /// <summary>
    ///     A project that references a transport package of LaunchPad's gets the AsyncAPI documents, whatever kind of project it is.
    /// </summary>
    [Test]
    [Arguments(HostModel.AspNetCore, ServerSentEvents)]
    [Arguments(HostModel.AspNetCore, SignalR)]
    [Arguments(HostModel.AspNetCore, Topics)]
    [Arguments(HostModel.GenericHost, Topics)]
    [Arguments(HostModel.GenericHost, Subscriptions)]
    [Arguments(HostModel.None, ServerSentEvents)]
    [Arguments(HostModel.None, Topics)]
    [Arguments(HostModel.None, Subscriptions)]
    public async Task Should_Add_AsyncApi_For_An_Event_Transport_Package(HostModel host, string transport) =>
        await ( await Added(host, [transport]) ).Should().BeEquivalentTo([AsyncApi]);

    /// <summary>
    ///     Nothing of events is added to a project without a sign of them. The packages every transport shares are none, nor is SignalR's
    ///     backplane, whose hubs are the application's own.
    /// </summary>
    [Test]
    [Arguments(HostModel.AspNetCore, null)]
    [Arguments(HostModel.GenericHost, null)]
    [Arguments(HostModel.None, null)]
    [Arguments(HostModel.AspNetCore, Npgsql)]
    [Arguments(HostModel.AspNetCore, SqlServer)]
    [Arguments(HostModel.AspNetCore, Sqlite)]
    [Arguments(HostModel.GenericHost, Sqlite)]
    [Arguments(HostModel.AspNetCore, Keryx)]
    [Arguments(HostModel.GenericHost, Keryx)]
    [Arguments(HostModel.AspNetCore, "Microsoft.AspNetCore.SignalR.StackExchangeRedis")]
    [Arguments(HostModel.None, "Rocket.Surgery.LaunchPad.Events")]
    [Arguments(HostModel.None, "Rocket.Surgery.LaunchPad.Events.Producers")]
    [Arguments(HostModel.None, AzureServiceBus)]
    [Arguments(HostModel.GenericHost, "Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions")]
    [Arguments(HostModel.GenericHost, "Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions")]
    [Arguments(HostModel.GenericHost, "Microsoft.Azure.Functions.Worker.Extensions.ServiceBus")]
    public async Task Should_Not_Add_An_Event_Package_Without_A_Transport(HostModel host, string? package) =>
        await ( await Added(host, package is null ? [] : [package]) ).Should().BeEmpty();

    /// <summary>
    ///     <c>Azure.Messaging.ServiceBus</c> adds the transport to an ASP.NET Core application, and the outbox where a provider it is tested with is
    ///     referenced too. The documents come with the transport.
    /// </summary>
    [Test]
    [Arguments(null, new[] { Topics, AsyncApi })]
    [Arguments(Npgsql, new[] { Topics, Outbox, AsyncApi })]
    [Arguments(SqlServer, new[] { Topics, Outbox, AsyncApi })]
    [Arguments(Sqlite, new[] { Topics, Outbox, AsyncApi })]
    [Arguments("Microsoft.EntityFrameworkCore.InMemory", new[] { Topics, AsyncApi })]
    public async Task Should_Add_The_Azure_Service_Bus_Packages_To_An_AspNetCore_Application(string? provider, string[] expected) =>
        await ( await Added(HostModel.AspNetCore, provider is null ? [ServiceBus] : [ServiceBus, provider]) ).Should().BeEquivalentTo(expected);

    /// <summary>
    ///     An Azure Functions application that references the package with the triggers receives, and is handled by Keryx as any other, once
    ///     where it has a database.
    /// </summary>
    [Test]
    [Arguments(Npgsql)]
    [Arguments(SqlServer)]
    [Arguments(Sqlite)]
    public async Task Should_Add_Only_The_Inbox_Beside_The_Azure_Functions_Triggers(string provider)
    {
        await ( await Added(HostModel.GenericHost, [AzureFunctions, Keryx]) ).Should().BeEmpty();
        await ( await Added(HostModel.GenericHost, [AzureFunctions, Keryx, provider]) ).Should().BeEquivalentTo([Inbox]);
        await ( await Added(HostModel.GenericHost, [AzureFunctions, provider]) ).Should().BeEquivalentTo([Inbox]);
        // One that sends too says so, as any other.
        await ( await Added(HostModel.GenericHost, [AzureFunctions, Topics, Keryx, provider]) ).Should().BeEquivalentTo([Outbox, Inbox, AsyncApi]);
        await ( await Added(HostModel.GenericHost, [AzureFunctions, Keryx, provider], "LaunchPadEnableEventsAzureServiceBus") ).Should().BeEmpty();
        await ( await Added(HostModel.GenericHost, [AzureFunctions, Keryx, provider], "LaunchPadEnableEventsConsumers") ).Should().BeEmpty();
        await ( await Added(HostModel.GenericHost, [AzureFunctions, Keryx, provider], "LaunchPadEnableEventsEntityFramework") ).Should().BeEmpty();
    }

    /// <summary>
    ///     An ASP.NET Core application with the triggers receives, so it gets the package that does, although it has no Keryx of its own.
    /// </summary>
    [Test]
    public async Task Should_Add_Receiving_To_An_AspNetCore_Application_With_The_Triggers()
    {
        await ( await Added(HostModel.AspNetCore, [ServiceBus, AzureFunctions]) ).Should().BeEquivalentTo([Topics, Subscriptions, AsyncApi]);
        await ( await Added(HostModel.AspNetCore, [ServiceBus, AzureFunctions], "LaunchPadEnableEventsConsumers") ).Should().BeEquivalentTo([Topics, AsyncApi]);
        await ( await Added(HostModel.AspNetCore, [Topics, Subscriptions, Npgsql, Keryx], "LaunchPadEnableEventsAzureServiceBus") ).Should().BeEmpty();
    }

    /// <summary>
    ///     A worker or a library that uses Azure Service Bus is left as it is: LaunchPad's package would bring Foundation, which gives every
    ///     <c>HttpClient</c> retries and service discovery. So is an application that opted out of the package that brings Foundation anyway.
    /// </summary>
    [Test]
    [Arguments(HostModel.WebAssembly, null)]
    [Arguments(HostModel.GenericHost, null)]
    [Arguments(HostModel.None, null)]
    [Arguments(HostModel.AspNetCore, "LaunchPadEnableAspNetCore")]
    public async Task Should_Not_Add_The_Azure_Service_Bus_Packages_Elsewhere(HostModel host, string? optOut) =>
        await ( await Added(host, [ServiceBus, Npgsql], optOut) ).Should().BeEmpty();

    /// <summary>
    ///     The outbox is added for the transport package too, in any kind of project.
    /// </summary>
    [Test]
    public async Task Should_Add_The_Outbox_For_The_Transport_Package() =>
        await ( await Added(HostModel.GenericHost, [Topics, Npgsql]) ).Should().BeEquivalentTo([Outbox, AsyncApi]);

    /// <summary>
    ///     The inbox is added beside the package that receives, which an ASP.NET Core application gets beside Keryx: Keryx handles what is received,
    ///     so an application without it only sends.
    /// </summary>
    [Test]
    [Arguments(Npgsql)]
    [Arguments(SqlServer)]
    [Arguments(Sqlite)]
    public async Task Should_Add_The_Inbox_Beside_Keryx(string provider)
    {
        await ( await Added(HostModel.GenericHost, [Subscriptions, provider, Keryx]) ).Should().BeEquivalentTo([Inbox, AsyncApi]);
        await ( await Added(HostModel.GenericHost, [Topics, Subscriptions, provider, Keryx]) ).Should().BeEquivalentTo([Outbox, Inbox, AsyncApi]);
        await ( await Added(HostModel.GenericHost, [Topics, provider, Keryx]) ).Should().BeEquivalentTo([Outbox, AsyncApi]);
        await ( await Added(HostModel.AspNetCore, [ServiceBus, provider, Keryx]) ).Should().BeEquivalentTo([Topics, Subscriptions, Outbox, Inbox, AsyncApi]);
        await ( await Added(HostModel.AspNetCore, [provider, Keryx]) ).Should().BeEmpty();
    }

    /// <summary>
    ///     What receives is added beside Keryx, whichever way the project gets the transport, and not without the transport.
    /// </summary>
    [Test]
    [Arguments(HostModel.AspNetCore, ServiceBus, new[] { Topics, Subscriptions, AsyncApi })]
    [Arguments(HostModel.AspNetCore, Subscriptions, new[] { AsyncApi })]
    [Arguments(HostModel.GenericHost, Subscriptions, new[] { AsyncApi })]
    [Arguments(HostModel.None, Subscriptions, new[] { AsyncApi })]
    [Arguments(HostModel.GenericHost, Topics, new[] { AsyncApi })]
    [Arguments(HostModel.GenericHost, ServiceBus, new string[0])]
    [Arguments(HostModel.AspNetCore, ServerSentEvents, new[] { AsyncApi })]
    public async Task Should_Add_What_Receives_Beside_Keryx(HostModel host, string package, string[] expected) =>
        await ( await Added(host, [package, Keryx]) ).Should().BeEquivalentTo(expected);

    /// <summary>
    ///     The libraries under the documents warn when they are trimmed, so a native AOT application gets the documents only for a transport
    ///     package it chose itself.
    /// </summary>
    [Test]
    [Arguments("PublishAot")]
    [Arguments("IsAotCompatible")]
    public async Task Should_Add_AsyncApi_To_A_Native_Aot_Project_Only_For_A_Transport_Package(string property)
    {
        await ( await Added(HostModel.AspNetCore, [ServiceBus], property, "true") ).Should().BeEquivalentTo([Topics]);
        await ( await Added(HostModel.AspNetCore, [ServerSentEvents], property, "true") ).Should().BeEquivalentTo([AsyncApi]);
    }

    /// <summary>
    ///     There is no ASP.NET Core shared framework for the browser, which the documents need.
    /// </summary>
    [Test]
    public async Task Should_Not_Add_AsyncApi_To_A_WebAssembly_Application() =>
        await ( await Added(HostModel.WebAssembly, [Topics]) ).Should().BeEmpty();

    /// <summary>
    ///     Each switch leaves its packages out, and the one of Azure Service Bus everything that follows from it.
    /// </summary>
    [Test]
    [Arguments("LaunchPadEnableEventsAsyncApi", new[] { Topics, Subscriptions, Outbox, Inbox })]
    [Arguments("LaunchPadEnableEventsEntityFramework", new[] { Topics, Subscriptions, AsyncApi })]
    [Arguments("LaunchPadEnableEventsConsumers", new[] { Topics, Outbox, AsyncApi })]
    [Arguments("LaunchPadEnableEventsAzureServiceBus", new string[0])]
    public async Task Should_Leave_A_Package_Out_When_Opted_Out(string property, string[] expected) =>
        await ( await Added(HostModel.AspNetCore, [ServiceBus, Npgsql, Keryx], property) ).Should().BeEquivalentTo(expected);

    /// <summary>
    ///     <c>LaunchPadEnableEventsAsyncApi</c> set to <c>false</c> leaves the documents out for a transport package too.
    /// </summary>
    /// <param name="transport">The transport package the application references.</param>
    [Test]
    [Arguments(ServerSentEvents)]
    [Arguments(SignalR)]
    [Arguments(Topics)]
    [Arguments(Subscriptions)]
    public async Task Should_Leave_AsyncApi_Out_For_A_Transport_Package_When_Opted_Out(string transport) =>
        await ( await Added(HostModel.AspNetCore, [transport], "LaunchPadEnableEventsAsyncApi") ).Should().BeEmpty();

    /// <summary>
    ///     An application that uses Azure Service Bus by hand gets the packages and declares no event host: it runs, and the build writes its
    ///     OpenAPI document and no other.
    /// </summary>
    [Test]
    public async Task Should_Change_Nothing_Without_An_Event_Host()
    {
        const string documentsAtBuild = "Microsoft.Extensions.ApiDescription.Server";
        using var tree = new SdkTree(await PackedSdk.Pack(), targetFramework);
        var application = HostModelShape
                         .Project(HostModel.AspNetCore, targetFramework)
                         .Property("OpenApiGenerateDocumentsOnBuild", "true")
                         .Property("OpenApiDocumentsDirectory", "documents")
                         .ItemPackageReference(ServiceBus, Repository.PackageVersion(ServiceBus, targetFramework))
                         .ItemPackageReference(documentsAtBuild, Repository.PackageVersion(documentsAtBuild, targetFramework));
        tree.AddProject("app", HostModel.AspNetCore, application);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "app", "Program.cs"), ByHandApp, Cancellation);

        await tree.Build("app", Cancellation);
        var output = await tree.Run("app", "print", Cancellation);

        await Directory.GetFiles(Path.Combine(tree.Directory, "app", "documents")).Select(Path.GetFileName).Should().BeEquivalentTo(["app.json"]);
        await output.Trim().ReplaceLineEndings("\n").Should().BeEqualTo(
            """
            /openapi/v1.json OK
            /asyncapi/internal.json NotFound
            """
        );
    }

    /// <summary>
    ///     Under central package management an application gets the packages without naming a LaunchPad version, as it gets the others.
    /// </summary>
    [Test]
    public async Task Should_Restore_The_Packages_With_Central_Package_Management()
    {
        using var tree = new SdkTree(await PackedSdk.Pack(), targetFramework);
        var versions = Microsoft.Build.Utilities.ProjectCreation.ProjectCreator.Create().Property("ManagePackageVersionsCentrally", "true");
        foreach (var package in new[] { ServiceBus, Npgsql })
        {
            versions.ItemInclude("PackageVersion", package, metadata: new Dictionary<string, string?> { ["Version"] = Repository.PackageVersion(package, targetFramework) });
        }

        tree.AddFile("Directory.Packages.props", versions);
        tree.AddProject("app", HostModel.AspNetCore, HostModelShape.Project(HostModel.AspNetCore, targetFramework, centralVersions: true).ItemPackageReference(ServiceBus).ItemPackageReference(Npgsql));

        await tree.Build("app", Cancellation);

        var assets = await File.ReadAllTextAsync(Path.Combine(tree.Directory, "app", "obj", "project.assets.json"), Cancellation);
        foreach (var package in new[] { Topics, Outbox, AsyncApi }) await assets.Should().Contain($"\"{package}/");
    }

    /// <summary>
    ///     The library declares an event host over Azure Service Bus and gets the outbox and the documents by its references. The worker that
    ///     uses it gets both through it, starts without an endpoint, a database or a namespace, and can be asked for its document.
    /// </summary>
    [Test]
    public async Task Should_Describe_The_Events_Of_A_Library_In_A_Worker()
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);

        var library = HostModelShape
                     .Project(HostModel.None, targetFramework)
                     .Property("RootNamespace", "Throwaway.Pads")
                     .ItemPackageReference(Topics, packed.Version)
                     .ItemPackageReference(Npgsql, Repository.PackageVersion(Npgsql, targetFramework));
        tree.AddProject("pads", HostModel.None, library);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "pads", "Program.cs"), Pads, Cancellation);
        tree.AddProject("worker", HostModel.GenericHost, HostModelShape.Project(HostModel.GenericHost, targetFramework).ItemProjectReference("../pads/pads.csproj"));
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "worker", "Program.cs"), Worker, Cancellation);

        await tree.Build("worker", Cancellation);
        var output = await tree.Run("worker", Cancellation);

        await output.Trim().ReplaceLineEndings("\n").Should().BeEqualTo(
            """
            started
            "asyncapi": "3.1.0"
            "address": "PadCleaned"
            """
        );
    }

    /// <summary>
    ///     A worker that references the transport and Keryx, and nothing else of LaunchPad's, handles the events it receives: the request and
    ///     the outcome work from the packages alone, and its document has the subscription. It has no database, so no inbox.
    /// </summary>
    [Test]
    public async Task Should_Handle_What_A_Worker_Receives()
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);
        var worker = HostModelShape
                    .Project(HostModel.GenericHost, targetFramework)
                    // As in the templates of the .NET SDK.
                    .Property("ImplicitUsings", "enable")
                    .ItemPackageReference(Subscriptions, packed.Version)
                    .ItemPackageReference(Keryx, Repository.PackageVersion(Keryx, targetFramework));
        tree.AddProject("receiver", HostModel.GenericHost, worker);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "receiver", "Program.cs"), Receiver, Cancellation);

        await tree.Build("receiver", Cancellation);
        var output = await tree.Run("receiver", Cancellation);

        await output.Trim().ReplaceLineEndings("\n").Should().BeEqualTo(
            """
            39A: Done
            nowhere: Reject
            "action": "receive"
            "subscription": "pad-crew"
            """
        );
    }

    /// <summary>
    ///     An application that only receives, without an inbox, has nothing that sends, not even the publisher: it creates its topic and
    ///     subscription, receives from them and settles what it was sent. The inbox shares its tables with the outbox and brings the publisher.
    /// </summary>
    [Test]
    public async Task Should_Receive_Without_What_Sends()
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);
        var worker = HostModelShape
                    .Project(HostModel.GenericHost, targetFramework)
                    .Property("ImplicitUsings", "enable")
                    .ItemPackageReference(Subscriptions, packed.Version)
                    .ItemPackageReference(Keryx, Repository.PackageVersion(Keryx, targetFramework));
        tree.AddProject("listener", HostModel.GenericHost, worker);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "listener", "Program.cs"), Listener, Cancellation);
        await tree.Build("listener", Cancellation);
        using var broker = new FakeServiceBus();
        broker.Subscribe("PadCleaned", "pad-crew");

        var running = tree.Run("listener", $"\"{broker.ConnectionString}\"", Cancellation);
        await using (var client = new ServiceBusClient(broker.ConnectionString))
        {
            var message = new ServiceBusMessage("""{"pad":"39A"}""") { MessageId = "1", ContentType = "application/json", ApplicationProperties = { ["cloudEvents_type"] = "PadCleaned" } };
            await client.CreateSender("PadCleaned").SendMessageAsync(message, Cancellation);
        }

        await ( await running ).Trim().Should().BeEqualTo("cleaned: 39A");
        await ( await broker.Settlement() ).Should().BeEqualTo(new Settled("PadCleaned/Subscriptions/pad-crew", "1", "completed", null, null, 1));
        var assemblies = Directory.GetFiles(Path.Combine(tree.Directory, "listener", "bin"), "*.dll", SearchOption.AllDirectories).Select(Path.GetFileNameWithoutExtension).ToArray();
        await assemblies.Should().Contain(Subscriptions);
        await assemblies.Where(z => z!.Contains("Producers", StringComparison.Ordinal)).Should().BeEmpty();
        await ( await tree.Property("listener", "KeryxHost", Cancellation) ).Should().BeEqualTo("true");
    }

    /// <summary>
    ///     With Entity Framework Core's provider beside them the SDK adds the inbox, and everything that uses it is written into the worker. There
    ///     is no database here, which only the inbox needs: no event gets to its handler, as the inbox comes before it.
    /// </summary>
    [Test]
    public async Task Should_Have_An_Inbox_In_A_Worker_That_Receives()
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);
        var worker = HostModelShape
                    .Project(HostModel.GenericHost, targetFramework)
                    .Property("ImplicitUsings", "enable")
                    .ItemPackageReference(Subscriptions, packed.Version)
                    .ItemPackageReference(Keryx, Repository.PackageVersion(Keryx, targetFramework))
                    .ItemPackageReference(Npgsql, Repository.PackageVersion(Npgsql, targetFramework));
        tree.AddProject("inbox", HostModel.GenericHost, worker);
        var program = Receiver.Replace(", Inbox = false", "", StringComparison.Ordinal)
                              .Replace("using var host =", "builder.Services.AddDbContext<PadContext>(options => options.UseNpgsql(\"Host=nowhere.invalid\"));\nusing var host =", StringComparison.Ordinal)
                              .Replace("using Keryx;", "using Keryx;\nusing Microsoft.EntityFrameworkCore;", StringComparison.Ordinal)
                    + "\npublic sealed class PadContext(DbContextOptions<PadContext> options) : DbContext(options);\n";
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "inbox", "Program.cs"), program, Cancellation);

        await tree.Build("inbox", Cancellation);
        var output = await tree.Run("inbox", Cancellation);

        await output.Trim().ReplaceLineEndings("\n").Should().BeEqualTo(
            """
            39A: SocketException
            nowhere: SocketException
            "action": "receive"
            "subscription": "pad-crew"
            """
        );
    }

    /// <summary>
    ///     An event that is delivered twice is handled once, in an application that only receives and has the inbox's package alone, and in one that
    ///     publishes an event in the same transaction and has both.
    /// </summary>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Handle_An_Event_Once(bool sends)
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);
        var worker = HostModelShape
                    .Project(HostModel.GenericHost, targetFramework)
                    .Property("ImplicitUsings", "enable")
                    .ItemPackageReference(Subscriptions, packed.Version)
                    .ItemPackageReference(Keryx, Repository.PackageVersion(Keryx, targetFramework))
                    .ItemPackageReference(Sqlite, Repository.PackageVersion(Sqlite, targetFramework));
        if (sends) worker.ItemPackageReference(Topics, packed.Version);
        tree.AddProject("once", HostModel.GenericHost, worker);
        var program = sends
            ? OnceReceiver.Replace("[Receives<PadCleaned>]", "[Receives<PadCleaned>]\n[Sends<PadReady>]", StringComparison.Ordinal)
                          .Replace("PadContext context, ", "PadContext context, IEventPublisher publisher, ", StringComparison.Ordinal)
                          .Replace("await context.SaveChangesAsync", "await publisher.PublishAsync(new PadReady(message.Event.Pad), cancellationToken: cancellationToken);\n        await context.SaveChangesAsync", StringComparison.Ordinal)
            // Nothing of the outbox comes with the inbox.
            : OnceReceiver.Replace("builder.Services.Configure<OutboxOptions>(options => options.SendInBackground = false);", "", StringComparison.Ordinal)
                          .Replace("context.Set<OutboxMessage>().CountAsync()", "Task.FromResult(context.Model.GetEntityTypes().Count(z => z.ClrType.Name.StartsWith(\"Outbox\")))", StringComparison.Ordinal);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "once", "Program.cs"), program, Cancellation);

        await tree.Build("once", Cancellation);
        var output = await tree.Run("once", Cancellation);

        await output.Trim().ReplaceLineEndings("\n").Should().BeEqualTo(
            $"""
            1: Done
            1: Done
            2: Done
            handled: 2
            waiting: {( sends ? 2 : 0 )}
            """
        );
        await Directory.GetFiles(Path.Combine(tree.Directory, "once", "bin"), $"{Outbox}.dll", SearchOption.AllDirectories).Any().Should().BeEqualTo(sends);
    }

    /// <summary>
    ///     Sending and receiving use what is internal to the package they share, so an application can't have it in another version.
    /// </summary>
    [Test]
    [Arguments(Outbox, Shared)]
    [Arguments(Inbox, Shared)]
    [Arguments(Topics, AzureServiceBus)]
    [Arguments(Subscriptions, AzureServiceBus)]
    public async Task Should_Ask_For_Exactly_Its_Own_Version_Of_The_Shared_Package(string package, string shared)
    {
        var packed = await PackedSdk.Pack();
        await using var archive = await ZipFile.OpenReadAsync(Path.Combine(packed.Feed.Folder, $"{package}.{packed.Version}.nupkg"), Cancellation);
        await using var nuspec = await archive.Entries.Single(z => z.FullName.EndsWith(".nuspec", StringComparison.Ordinal)).OpenAsync(Cancellation);
        var dependencies = ( await XDocument.LoadAsync(nuspec, LoadOptions.None, Cancellation) ).Descendants().Where(z => z.Name.LocalName == "dependency").ToArray();

        await dependencies.Where(z => (string?)z.Attribute("id") == shared).Select(z => (string)z.Attribute("version")!).Distinct().Should().BeEquivalentTo([$"[{packed.Version}]"]);
    }

    /// <summary>
    ///     A native AOT application that references a transport package serves its document, and only the libraries under it warn.
    /// </summary>
    [Test]
    public async Task Should_Describe_The_Events_Of_A_Native_Aot_Application()
    {
        if (await NativeAot.ToolchainMissing(Cancellation) is { } reason) Skip.Test(reason);

        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);
        var application = HostModelShape
                         .Project(HostModel.AspNetCore, targetFramework)
                         .Property("PublishAot", "true")
                         .ItemPackageReference(ServerSentEvents, packed.Version);
        tree.AddProject("aot", HostModel.AspNetCore, application);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "aot", "Program.cs"), AotApp, Cancellation);

        var (publish, folder) = await tree.Publish("aot", RuntimeInformation.RuntimeIdentifier, Cancellation);
        var output = await NativeAot.Run(folder, "aot", Cancellation);

        await NativeAot.Warnings(publish).Where(z => z.Contains("LaunchPad", StringComparison.Ordinal)).Should().BeEmpty();
        await output.Trim().ReplaceLineEndings("\n").Should().BeEqualTo(
            """
            "asyncapi": "3.1.0"
            "address": "/events/pad"
            """
        );
    }

    /// <summary>
    ///     The event packages the SDK adds to a project that references <paramref name="packages" />.
    /// </summary>
    private async Task<IReadOnlyList<string>> Added(HostModel host, string[] packages, string? property = null, string value = "false")
    {
        using var tree = new SdkTree(await PackedSdk.Pack(), targetFramework);
        var project = HostModelShape.Project(host, targetFramework);
        if (property is { }) project.Property(property, value);
        foreach (var package in packages) project.ItemPackageReference(package);
        tree.AddProject("app", host, project);

        string[] events = [AsyncApi, AzureServiceBus, Topics, Subscriptions, Outbox, Inbox, Shared, Receiving, ServerSentEvents, SignalR, "Rocket.Surgery.LaunchPad.Events", "Rocket.Surgery.LaunchPad.Events.Producers", "Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions", "Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions", AzureFunctions];
        var references = ( await tree.Evaluate("app", Cancellation) ).PackageReferences;
        return [.. events.Where(z => references.Contains($"{z} {{LaunchPadVersion}} (SDK)"))];
    }

    private const string ByHandApp = """
        #nullable enable
        using System;
        using System.Linq;
        using System.Net.Http;
        using Azure.Messaging.ServiceBus;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.AspNetCore.Http;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Logging;
        using Throwaway;

        var builder = WebApplication.CreateBuilder(args);
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton(_ => new ServiceBusClient("Endpoint=sb://nowhere.invalid;SharedAccessKeyName=none;SharedAccessKey=none"));
        await using var app = await builder.ConfigureDovetail();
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
                using var response = await client.GetAsync(path);
                Console.WriteLine($"{path} {response.StatusCode}");
            }
        }

        await app.StopAsync();
        """;

    private const string Pads = """
        using Microsoft.EntityFrameworkCore;
        using Rocket.Surgery.LaunchPad.Events;

        namespace Throwaway.Pads;

        public sealed class PadContext(DbContextOptions<PadContext> options) : DbContext(options);

        [Event]
        public partial record PadCleaned(string Pad);

        [EventHost(EventTransport.AzureServiceBus)]
        [Sends<PadCleaned>]
        public static partial class PadEvents;
        """;

    private const string Worker = """
        #nullable enable
        using System;
        using System.Linq;
        using System.Threading;
        using Bielu.AspNetCore.AsyncApi.Services;
        using ByteBard.AsyncAPI;
        using ByteBard.AsyncAPI.Models;
        using Microsoft.EntityFrameworkCore;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Hosting;
        using Microsoft.Extensions.Logging;
        using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
        using Throwaway;
        using Throwaway.Pads;

        var builder = Host.CreateApplicationBuilder(args);
        builder.Logging.ClearProviders();
        builder.Services.AddDbContext<PadContext>(options => options.UseNpgsql("Host=nowhere.invalid"));
        builder.Services.Configure<AzureServiceBusOptions>(options => options.ConnectionString = "Endpoint=sb://nowhere.invalid;SharedAccessKeyName=none;SharedAccessKey=none");
        using var host = await builder.ConfigureDovetail();
        await host.StartAsync();
        Console.WriteLine("started");
        var document = await host.Services.GetRequiredKeyedService<IAsyncApiDocumentProvider>("internal").GetAsyncApiDocumentAsync(CancellationToken.None);
        foreach (var line in document.SerializeAsJson(AsyncApiVersion.AsyncApi3_0).Split('\n').Select(z => z.Trim().TrimEnd(',')))
        {
            if (line.StartsWith("\"asyncapi\"") || line.StartsWith("\"address\"")) Console.WriteLine(line);
        }

        await host.StopAsync();
        """;

    private const string Receiver = """
        #nullable enable
        using System;
        using System.Linq;
        using System.Text.Json.Serialization;
        using System.Threading;
        using System.Threading.Tasks;
        using Bielu.AspNetCore.AsyncApi.Services;
        using ByteBard.AsyncAPI;
        using ByteBard.AsyncAPI.Models;
        using Keryx;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Hosting;
        using Microsoft.Extensions.Logging;
        using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
        using Rocket.Surgery.LaunchPad.Events;
        using Rocket.Surgery.LaunchPad.Foundation;
        using Throwaway;

        var builder = Host.CreateApplicationBuilder(args);
        builder.Logging.ClearProviders();
        builder.Services.Configure<AzureServiceBusOptions>(
            options =>
            {
                options.ConnectionString = "Endpoint=sb://nowhere.invalid;SharedAccessKeyName=none;SharedAccessKey=none";
                // There is no namespace: the events come from below.
                options.Receive = false;
            }
        );
        builder.Services.AddJsonTypeInfoResolver(ReceiverJson.Default);
        using var host = await builder.ConfigureDovetail();
        await host.StartAsync();
        foreach (var pad in new[] { "39A", "" })
        {
            await using var scope = host.Services.CreateAsyncScope();
            string answer;
            try
            {
                var outcome = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new OnPadCleaned.Message(new PadCleaned(pad)) { Id = "1", Subscription = "pad-crew" });
                answer = outcome.Value!.GetType().Name;
            }
            catch (Exception e)
            {
                answer = e.GetBaseException().GetType().Name;
            }

            Console.WriteLine($"{(pad is "" ? "nowhere" : pad)}: {answer}");
        }

        var document = await host.Services.GetRequiredKeyedService<IAsyncApiDocumentProvider>("internal").GetAsyncApiDocumentAsync(CancellationToken.None);
        foreach (var line in document.SerializeAsJson(AsyncApiVersion.AsyncApi3_0).Split('\n').Select(z => z.Trim().TrimEnd(',')))
        {
            if (line.StartsWith("\"action\"") || line.StartsWith("\"subscription\"")) Console.WriteLine(line);
        }

        await host.StopAsync();

        [Event]
        public partial record PadCleaned(string Pad);

        [JsonSerializable(typeof(PadCleaned))]
        internal sealed partial class ReceiverJson : JsonSerializerContext;

        [EventHost(EventTransport.AzureServiceBus, Subscription = "pad-crew", Inbox = false)]
        [Receives<PadCleaned>]
        public static partial class PadReceipts;

        public static partial class OnPadCleaned
        {
            public sealed record Message(PadCleaned Event) : Received<PadCleaned>(Event);

            // A received event is its producer's and is never validated: the handler rejects what it can't use.
            private static ValueTask<Outcome> Handle(Message message)
            {
                Outcome outcome = message.Event.Pad switch { "" => new Reject("No pad"), _ => new Done() };
                return new(outcome);
            }
        }
        """;

    private const string Listener = """
        #nullable enable
        using System.Text.Json.Serialization;
        using Keryx;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Hosting;
        using Microsoft.Extensions.Logging;
        using Rocket.Surgery.LaunchPad.Events;
        using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
        using Rocket.Surgery.LaunchPad.Foundation;
        using Throwaway;

        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton<Cleaned>();
        builder.Services.Configure<AzureServiceBusOptions>(options => options.ConnectionString = args[0]);
        builder.Services.AddJsonTypeInfoResolver(ListenerJson.Default);
        using var host = await builder.ConfigureDovetail();
        await host.StartAsync();
        Console.WriteLine($"cleaned: {await host.Services.GetRequiredService<Cleaned>().Pad.Task.WaitAsync(TimeSpan.FromSeconds(60))}");
        // It waits until the event is settled.
        await host.StopAsync();

        [Event]
        public partial record PadCleaned(string Pad);

        public sealed class Cleaned
        {
            public TaskCompletionSource<string> Pad { get; } = new();
        }

        [JsonSerializable(typeof(PadCleaned))]
        internal sealed partial class ListenerJson : JsonSerializerContext;

        [EventHost(EventTransport.AzureServiceBus, Subscription = "pad-crew", Inbox = false)]
        [Receives<PadCleaned>]
        public static partial class PadReceipts;

        public static partial class OnPadCleaned
        {
            public sealed record Message(PadCleaned Event) : Received<PadCleaned>(Event);

            private static ValueTask<Outcome> Handle(Message message, Cleaned cleaned)
            {
                cleaned.Pad.TrySetResult(message.Event.Pad);
                return new(new Done());
            }
        }
        """;

    private const string OnceReceiver = """
        #nullable enable
        using System;
        using System.Linq;
        using System.Text.Json.Serialization;
        using System.Threading;
        using System.Threading.Tasks;
        using Keryx;
        using Microsoft.EntityFrameworkCore;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Hosting;
        using Microsoft.Extensions.Logging;
        using Rocket.Surgery.LaunchPad.Events;
        using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
        using Rocket.Surgery.LaunchPad.Foundation;
        using Throwaway;

        var builder = Host.CreateApplicationBuilder(args);
        builder.Logging.ClearProviders();
        builder.Services.AddDbContext<PadContext>(options => options.UseSqlite("Data Source=pads.db"));
        builder.Services.Configure<OutboxOptions>(options => options.SendInBackground = false);
        builder.Services.Configure<AzureServiceBusOptions>(
            options =>
            {
                options.ConnectionString = "Endpoint=sb://nowhere.invalid;SharedAccessKeyName=none;SharedAccessKey=none";
                // There is no namespace: the events come from below.
                options.Receive = false;
            }
        );
        builder.Services.AddJsonTypeInfoResolver(OnceJson.Default);
        using var host = await builder.ConfigureDovetail();
        await using (var scope = host.Services.CreateAsyncScope()) await scope.ServiceProvider.GetRequiredService<PadContext>().Database.EnsureCreatedAsync();
        await host.StartAsync();
        foreach (var id in new[] { "1", "1", "2" })
        {
            await using var scope = host.Services.CreateAsyncScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new OnPadCleaned.Message(new PadCleaned("39A")) { Id = id, Subscription = "pad-crew" });
            Console.WriteLine($"{id}: {outcome.Value!.GetType().Name}");
        }

        await using (var scope = host.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<PadContext>();
            Console.WriteLine($"handled: {await context.Cleanings.CountAsync()}");
            Console.WriteLine($"waiting: {await context.Set<OutboxMessage>().CountAsync()}");
        }

        await host.StopAsync();

        [Event]
        public partial record PadCleaned(string Pad);

        [Event]
        public partial record PadReady(string Pad);

        public sealed class Cleaning
        {
            public int Id { get; set; }

            public required string Pad { get; set; }
        }

        public sealed class PadContext(DbContextOptions<PadContext> options) : DbContext(options)
        {
            public DbSet<Cleaning> Cleanings => Set<Cleaning>();
        }

        [JsonSerializable(typeof(PadCleaned))]
        [JsonSerializable(typeof(PadReady))]
        internal sealed partial class OnceJson : JsonSerializerContext;

        [EventHost(EventTransport.AzureServiceBus, Subscription = "pad-crew")]
        [Receives<PadCleaned>]
        public static partial class PadReceipts;

        public static partial class OnPadCleaned
        {
            public sealed record Message(PadCleaned Event) : Received<PadCleaned>(Event);

            private static async ValueTask<Outcome> Handle(Message message, PadContext context, CancellationToken cancellationToken)
            {
                context.Cleanings.Add(new() { Pad = message.Event.Pad });
                await context.SaveChangesAsync(cancellationToken);
                return new Done();
            }
        }
        """;

    private const string AotApp = """
        #nullable enable
        using System;
        using System.Linq;
        using System.Net.Http;
        using System.Text.Json.Serialization;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Logging;
        using Rocket.Surgery.LaunchPad.Events;
        using Throwaway;

        var builder = WebApplication.CreateSlimBuilder(args);
        builder.Logging.ClearProviders();
        builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJson.Default));
        await using var app = await builder.ConfigureDovetail();
        app.Urls.Add("http://127.0.0.1:0");
        app.MapPadEvents();
        await app.StartAsync();
        using (var client = new HttpClient { BaseAddress = new Uri(app.Urls.First()) })
        {
            var document = await client.GetStringAsync("/asyncapi/internal.json");
            foreach (var line in document.Split('\n').Select(z => z.Trim().TrimEnd(',')))
            {
                if (line.StartsWith("\"asyncapi\"") || line.StartsWith("\"address\"")) Console.WriteLine(line);
            }
        }

        await app.StopAsync();

        [Event]
        public partial record PadCleaned(string Pad);

        [JsonSerializable(typeof(PadCleaned))]
        internal sealed partial class AppJson : JsonSerializerContext;

        [EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true)]
        [Sends<PadCleaned>]
        public static partial class PadEvents;
        """;
}
