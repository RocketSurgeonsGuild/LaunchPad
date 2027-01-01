using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Rocket.Surgery.LaunchPad.AspNetCore;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.LaunchControl;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<LaunchContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("launches")));
builder.Services.Configure<AzureServiceBusOptions>(builder.Configuration.GetSection("AzureServiceBus"));
builder.Services.AddJsonTypeInfoResolver(LaunchControlJsonContext.Default);

var app = await builder.ConfigureDovetail();
app.UseExceptionHandler();
app.UseLaunchPadRequestLogging();

app.MapLaunchesEndpoints();
app.MapLaunchPadHealthChecks();

// For a sample: an application in production applies its migrations when it is deployed, and not from each instance.
// GetDocument.Insider is the build, which runs the application to write its documents and has no database.
if (app.Environment.IsDevelopment() && Assembly.GetEntryAssembly()?.GetName().Name != "GetDocument.Insider")
{
    await using var scope = app.Services.CreateAsyncScope();
    var database = scope.ServiceProvider.GetRequiredService<LaunchContext>().Database;
    await database.MigrateAsync();
}

await app.RunAsync();
