using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Foundation;

using Showcase.Archive;

var builder = FunctionsApplication.CreateBuilder(args);

// Aspire's client for the database the AppHost makes: it reads the connection string "archive".
builder.AddNpgsqlDbContext<ArchiveContext>("archive");
// Where the outbox sends. Receiving is Azure Functions' own: its triggers read the setting "ServiceBus", which the AppHost sets to the same namespace.
builder.Services.Configure<AzureServiceBusOptions>(builder.Configuration.GetSection("AzureServiceBus"));
builder.Services.AddJsonTypeInfoResolver(ArchiveJsonContext.Default);
builder.Services.TryAddSingleton(TimeProvider.System);
builder.Services.AddScoped<Archivist>();

using var host = await builder.ConfigureDovetail();

// For a sample: the archive has no migrations, and makes its tables (the outbox's and the inbox's among them) in the empty database the
// AppHost gives it. An application in production has migrations, and applies them when it is deployed.
if (host.Services.GetRequiredService<IHostEnvironment>().IsDevelopment())
{
    await using var scope = host.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ArchiveContext>().Database.EnsureCreatedAsync();
}

await host.RunAsync();
