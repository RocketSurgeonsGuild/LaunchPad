// The showcase: a rocket company in four applications, and everything they need to run.
//
//   factory       builds boosters and payloads                       gRPC
//   launch-site   keeps them, plans launches, mounts the rockets     HTTP, described in OpenAPI
//   control-room  launches and flies them, says where they are       GraphQL, server-sent events, SignalR
//   dashboard     shows all three to a signed-in user                Blazor Server
//   archive       keeps a record of every flight                     Azure Functions: Service Bus triggers and timers
//   mission-tool  orders and plans from a terminal                   a command line tool with a service account
//
// The AppHost makes what they share before any of them starts: a PostgreSQL database for each service, Valkey for their caches, Azure
// Service Bus (Floci's emulator) with every topic and subscription, and Zitadel with the roles, applications and users to sign in with.

var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres");
var cache = builder.AddValkey("cache");
var serviceBus = builder.AddShowcaseServiceBus();
var identity = builder.AddShowcaseIdentity(postgres);

var factory = builder.AddService("factory", "Showcase.Factory", http: false)
                     .WithBackingServices(postgres.AddDatabase("factory-db", "factory"), "factory", cache, serviceBus)
                     .WithIdentity(identity);

var launchSite = builder.AddService("launch-site", "Showcase.LaunchSite")
                        .WithBackingServices(postgres.AddDatabase("launch-site-db", "launch_site"), "launch-site", cache, serviceBus)
                        .WithIdentity(identity)
                        .WithHttpHealthCheck("/health", endpointName: "http");
launchSite.WithUrl($"{launchSite.GetEndpoint("https")}/scalar", "Scalar");

var controlRoom = builder.AddService("control-room", "Showcase.ControlRoom")
                         .WithBackingServices(postgres.AddDatabase("control-room-db", "control_room"), "control-room", cache: null, serviceBus)
                         .WithIdentity(identity)
                         .WithHttpHealthCheck("/health", endpointName: "http");
controlRoom.WithUrl($"{controlRoom.GetEndpoint("https")}/graphql", "Nitro")
           .WithUrl($"{controlRoom.GetEndpoint("https")}/scalar", "Scalar");

// The one a person opens. It signs its users in at Zitadel, and calls the three services as the user who is signed in.
var dashboard = builder.AddService("dashboard", "Showcase.Dashboard")
                       .WithReference(cache, ShowcaseNames.Cache)
                       .WaitFor(cache)
                       .WithReference(factory)
                       .WithReference(launchSite)
                       .WithReference(controlRoom)
                       .WaitFor(factory)
                       .WaitFor(launchSite)
                       .WaitFor(controlRoom)
                       .WithSignIn(identity)
                       .WithHttpHealthCheck("/health", endpointName: "http");
dashboard.WithUrl($"{dashboard.GetEndpoint("https")}/", "Dashboard");
// Zitadel sends a user back here after the sign-in, so it has to know the address before the first one signs in.
identity.WithDashboard(dashboard.GetEndpoint("https"));

// The mission archive runs in the Azure Functions host, so this computer needs the Azure Functions Core Tools (func). Aspire gives the host
// the storage account it keeps its timers in (Azurite, in a container). LaunchPad adds a Service Bus trigger for each event the archive
// receives, and the two timers: one sends its outbox, the other deletes what its inbox remembers.
var archiveDatabase = postgres.AddDatabase("archive-db", "archive");
builder.AddAzureFunctionsProject("archive", "../Showcase.Archive/Showcase.Archive.csproj")
       .WithEnvironment("DOTNET_ENVIRONMENT", builder.Environment.EnvironmentName)
       .WithEnvironment("ConnectionStrings__archive", archiveDatabase)
       .WaitFor(archiveDatabase)
        // The triggers are the host's, and read the setting "ServiceBus"; what the archive sends goes where LaunchPad's options say.
       .WithEnvironment("ServiceBus", serviceBus)
       .WithEnvironment("AzureServiceBus__ConnectionString", serviceBus)
       .WaitFor(serviceBus)
        // Every ten seconds, and once an hour. The schedules are NCRONTAB expressions, with seconds first.
       .WithEnvironment("LaunchPadOutboxSchedule", "*/10 * * * * *")
       .WithEnvironment("LaunchPadInboxSchedule", "0 0 * * * *")
        // The host stops receiving before it stops the application. Without it an event can end in the dead-letter queue unhandled.
       .WithEnvironment("FUNCTIONS_ENABLE_DRAIN_ON_APP_STOPPING", "true");

// The command line tool has no user: it signs in as its service account. It runs once and ends, so it starts when somebody asks for it in
// Aspire's dashboard (or runs it in a terminal with the same settings).
builder.AddDotnetProject("mission-tool", "../Showcase.MissionTool/Showcase.MissionTool.csproj", static options => options.ExcludeLaunchProfile = true)
       .WithEnvironment("DOTNET_ENVIRONMENT", builder.Environment.EnvironmentName)
       .WithArgs("status")
       .WithReference(factory)
       .WithReference(launchSite)
       .WaitFor(launchSite)
       .WithServiceAccount(identity)
       .WithExplicitStart();

builder.Build().Run();
