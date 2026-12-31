using Rocket.Surgery.LaunchPad.AspNetCore;

using Sample.Restful;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddControllersAsServices();
builder.Services.AddSampleOpenApiSchemas();
// In Development the tokens of `dotnet user-jwts` (appsettings.Development.json). Elsewhere no token is accepted until an issuer is configured.
builder.Services.AddAuthentication().AddJwtBearer();

var app = await builder.ConfigureDovetail();
app.UseExceptionHandler();
app.UseHttpsRedirection();

app.UseLaunchPadRequestLogging();

app.UseRouting();

app.MapOpenApi();
app
   .UseSwaggerUI()
   .UseReDoc();

app.UseAuthentication();
app.UseAuthorization();
app.MapLaunchPadHealthChecks();

app.MapControllers();

app.Run();

namespace Sample.Restful
{
    public partial class Program;
}
