using System.Reflection;

using Microsoft.EntityFrameworkCore;

using ProtoBuf.Grpc.Server;

using Rocket.Surgery.LaunchPad.AspNetCore;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

using Showcase.Factory;
using Showcase.Factory.Domain;
using Showcase.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

// Aspire's client for the database the AppHost makes: it reads the connection string "factory", and adds a health check, retries and telemetry.
builder.AddNpgsqlDbContext<FactoryContext>("factory");
builder.Services.Configure<AzureServiceBusOptions>(builder.Configuration.GetSection("AzureServiceBus"));
builder.Services.Configure<FactoryOptions>(builder.Configuration.GetSection("Factory"));
// FusionCache for what is read often, in memory and in the AppHost's Valkey.
builder.Services.AddJsonTypeInfoResolver(FactoryJsonContext.Default);
builder.AddShowcaseCache(FactoryJsonContext.Default);
builder.Services.AddCodeFirstGrpc();
// The tokens are Zitadel's, which the AppHost runs. A token has the roles of its user, and this says what each may do here.
builder.AddShowcaseEventDocuments();
builder.AddShowcaseAuthentication(roles => roles.Add("factory-manager", Scopes.Read, Scopes.Order).Add("observer", Scopes.Read));
builder.Services.AddHostedService<AssemblyLine>();

var app = await builder.ConfigureDovetail();

// `dotnet run -- proto` writes the .proto of the service, which the dashboard generates its client from (specs/factory.proto).
if (args is ["proto", var path])
{
    await File.WriteAllTextAsync(path, FactoryService.GetProto());
    return;
}

app.UseExceptionHandler();
app.UseLaunchPadRequestLogging();
app.UseAuthentication();
app.UseAuthorization();

app.MapFactoryService();
app.MapLaunchPadHealthChecks();

// For a sample: an application in production applies its migrations when it is deployed, and not from each instance.
// GetDocument.Insider is the build, which runs the application to write its documents and has no database.
if (app.Environment.IsDevelopment() && Assembly.GetEntryAssembly()?.GetName().Name != "GetDocument.Insider")
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<FactoryContext>().Database.MigrateAsync();
}

await app.RunAsync();
