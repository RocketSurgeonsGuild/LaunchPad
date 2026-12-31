using Microsoft.EntityFrameworkCore;
using Rocket.Surgery.LaunchPad.AspNetCore;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Tracking;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<TrackingContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("tracking")));
builder.Services.Configure<AzureServiceBusOptions>(builder.Configuration.GetSection("AzureServiceBus"));
builder.Services.AddJsonTypeInfoResolver(TrackingJsonContext.Default);

var app = await builder.ConfigureDovetail();
app.UseExceptionHandler();
app.UseLaunchPadRequestLogging();

// wwwroot/index.html, which shows what TrackingEvents pushes
app.UseFileServer();
app.MapTracksEndpoints();
app.MapTrackingEvents();
app.MapLaunchPadHealthChecks();

// For a sample: an application in production applies its migrations when it is deployed, and not from each instance.
if (app.Environment.IsDevelopment() && !DocumentBuild.IsRunning)
{
    await using var scope = app.Services.CreateAsyncScope();
    var database = scope.ServiceProvider.GetRequiredService<TrackingContext>().Database;
    await database.MigrateAsync();
}

await app.RunAsync();
