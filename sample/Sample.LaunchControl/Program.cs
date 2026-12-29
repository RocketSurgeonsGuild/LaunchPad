using Microsoft.EntityFrameworkCore;

using Rocket.Surgery.LaunchPad.AspNetCore;
using Rocket.Surgery.LaunchPad.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events;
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
if (app.Environment.IsDevelopment() && !DocumentBuild.IsRunning)
{
    await using var scope = app.Services.CreateAsyncScope();
    var database = scope.ServiceProvider.GetRequiredService<LaunchContext>().Database;
    // A stopgap for a fault of LaunchPad's outbox and inbox, to be removed with it (#3511): when Entity Framework Core creates the table of its
    // migrations, it creates theirs too, and the first migration then fails as they exist. It doesn't when it finds its table.
    await database.ExecuteSqlRawAsync(
        """CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" ("MigrationId" varchar(150) PRIMARY KEY, "ProductVersion" varchar(32) NOT NULL)"""
    );
    await database.MigrateAsync();
}

await app.RunAsync();
