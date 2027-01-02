using System.Reflection;

using Microsoft.EntityFrameworkCore;

using Rocket.Surgery.LaunchPad.AspNetCore;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Foundation;

using Showcase.LaunchSite;
using Showcase.LaunchSite.Domain;
using Showcase.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

// Aspire's client for the database the AppHost makes: it reads the connection string "launch-site", and adds a health check, retries and telemetry.
builder.AddNpgsqlDbContext<LaunchSiteContext>("launch-site");
builder.Services.Configure<AzureServiceBusOptions>(builder.Configuration.GetSection("AzureServiceBus"));
builder.Services.AddJsonTypeInfoResolver(LaunchSiteJsonContext.Default);
builder.Services.AddScoped<PadCrew>();
// FusionCache for what is read often, in memory and in the AppHost's Valkey.
builder.AddShowcaseCache(LaunchSiteJsonContext.Default);
// LaunchPad keeps the answers of idempotent requests in HybridCache, which uses the same Valkey: a second instance knows the key too.
builder.Services.AddHybridCache();
// The tokens are Zitadel's, which the AppHost runs. A token has the roles of its user, and this says what each may do here.
builder.AddShowcaseEventDocuments();
builder.AddShowcaseAuthentication(roles => roles.Add("launch-director", Scopes.Read, Scopes.Plan).Add("observer", Scopes.Read));

var app = await builder.ConfigureDovetail();
app.UseExceptionHandler();
app.UseLaunchPadRequestLogging();
app.UseAuthentication();
app.UseAuthorization();

app.MapInventoryEndpoints();
app.MapLaunchesEndpoints();
app.MapLaunchPadHealthChecks();

// For a sample: an application in production applies its migrations when it is deployed, and not from each instance.
// GetDocument.Insider is the build, which runs the application to write its documents and has no database.
if (app.Environment.IsDevelopment() && Assembly.GetEntryAssembly()?.GetName().Name != "GetDocument.Insider")
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<LaunchSiteContext>().Database.MigrateAsync();
}

await app.RunAsync();
