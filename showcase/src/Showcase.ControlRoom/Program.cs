using System.Reflection;

using HotChocolate.Execution;

using Microsoft.EntityFrameworkCore;

using Rocket.Surgery.LaunchPad.AspNetCore;
using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

using Showcase.ControlRoom;
using Showcase.ControlRoom.Domain;
using Showcase.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

// Aspire's client for the database the AppHost makes: it reads the connection string "control-room", and adds a health check, retries and telemetry.
builder.AddNpgsqlDbContext<ControlRoomContext>("control-room");
builder.Services.Configure<AzureServiceBusOptions>(builder.Configuration.GetSection("AzureServiceBus"));
builder.Services.Configure<ControlRoomOptions>(builder.Configuration.GetSection("ControlRoom"));
builder.Services.AddHostedService<FlightDirector>();
// The tokens are Zitadel's, which the AppHost runs. A token has the roles of its user, and this says what each may do here.
builder.Services.AddJsonTypeInfoResolver(ControlRoomJsonContext.Default);
builder.AddShowcaseEventDocuments();
builder.AddShowcaseAuthentication(roles => roles.Add("flight-controller", Scopes.Read, Scopes.Control).Add("observer", Scopes.Read));
// The rule of the queries, which read the database without a request: the same a request that lists the flights would state.
builder.Services.AddAuthorizationBuilder().AddPolicy(
    FlightQueries.ReadsFlights,
    static policy => policy.AddRequirements([.. new RequireScopeAttribute(Scopes.Read).GetRequirements()])
);

builder.Services
       .AddGraphQLServer()
       .AddAuthorization()
       // A pad's place as GeoJSON
       .AddSpatialTypes()
       .AddQueryType()
       .AddMutationType()
       .AddTypeExtension<FlightQueries>()
       // The generated mutations, with their input and answer types named
       .AddFlightMutations()
       .ModifyRequestOptions(options => options.IncludeExceptionDetails = builder.Environment.IsDevelopment());

var app = await builder.ConfigureDovetail();
app.UseExceptionHandler();
app.UseLaunchPadRequestLogging();
app.UseAuthentication();
app.UseAuthorization();

app.MapGraphQL();
app.MapTelemetryStream(); // GET /events/telemetry-stream
app.MapTelemetryHub(); // the hub at /events/telemetry-hub
app.MapLaunchPadHealthChecks();

// `dotnet run -- schema ../../specs/control-room.graphql` writes the schema, which the dashboard generates its client from.
if (args is ["schema", var path])
{
    var executor = await app.Services.GetRequestExecutorAsync();
    await File.WriteAllTextAsync(path, executor.Schema.ToString());
    return;
}

// For a sample: an application in production applies its migrations when it is deployed, and not from each instance.
// GetDocument.Insider is the build, which runs the application to write its documents and has no database.
if (app.Environment.IsDevelopment() && Assembly.GetEntryAssembly()?.GetName().Name != "GetDocument.Insider")
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ControlRoomContext>().Database.MigrateAsync();
}

await app.RunAsync();
