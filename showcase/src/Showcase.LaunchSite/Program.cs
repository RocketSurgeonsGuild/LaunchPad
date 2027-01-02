using System.Reflection;

using Microsoft.EntityFrameworkCore;

using Rocket.Surgery.LaunchPad.AspNetCore;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Foundation;

using Showcase.LaunchSite;
using Showcase.LaunchSite.Domain;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<LaunchSiteContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("launch-site")));
builder.Services.Configure<AzureServiceBusOptions>(builder.Configuration.GetSection("AzureServiceBus"));
builder.Services.AddJsonTypeInfoResolver(LaunchSiteJsonContext.Default);
builder.Services.AddScoped<PadCrew>();
builder.Services.AddHybridCache();
// The tokens are the identity provider's: the AppHost says where it is (Authentication:Schemes:Bearer).
builder.Services.AddAuthentication().AddJwtBearer();
builder.Services.AddAuthorization();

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
