using System.Reflection;

using Microsoft.EntityFrameworkCore;

using ProtoBuf.Grpc.Server;

using Rocket.Surgery.LaunchPad.AspNetCore;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

using Showcase.Factory;
using Showcase.Factory.Domain;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<FactoryContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("factory")));
builder.Services.Configure<AzureServiceBusOptions>(builder.Configuration.GetSection("AzureServiceBus"));
builder.Services.Configure<FactoryOptions>(builder.Configuration.GetSection("Factory"));
builder.Services.AddCodeFirstGrpc();
// The tokens are the identity provider's: the AppHost says where it is (Authentication:Schemes:Bearer).
builder.Services.AddAuthentication().AddJwtBearer();
builder.Services.AddAuthorization();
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
