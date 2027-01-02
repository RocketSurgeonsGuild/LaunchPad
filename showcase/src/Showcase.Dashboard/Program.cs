using Rocket.Surgery.LaunchPad.AspNetCore;

using Showcase.Dashboard;
using Showcase.Dashboard.Components;
using Showcase.Dashboard.Identity;
using Showcase.Dashboard.Services;
using Showcase.Dashboard.Telemetry;
using Showcase.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

// Blazor Server: the pages run here, beside the clients of the three services, and the browser gets what they render.
// One page, the map, runs in the browser instead (Showcase.Dashboard.Client).
builder.Services.AddRazorComponents().AddInteractiveServerComponents().AddInteractiveWebAssemblyComponents();
// FusionCache, in memory and in the AppHost's Valkey: where the tokens of the signed-in users are kept.
builder.AddShowcaseCache(DashboardJsonContext.Default);
builder.AddDashboardSignIn();
builder.AddServiceClients();

var app = await builder.ConfigureDovetail();
app.UseExceptionHandler();
app.UseLaunchPadRequestLogging();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets().AllowAnonymous();
app.MapDashboardSignIn();
// Every page needs a user: whoever has none is sent to the identity provider.
app.MapRazorComponents<App>()
   .AddInteractiveServerRenderMode()
   .AddInteractiveWebAssemblyRenderMode()
   .AddAdditionalAssemblies(typeof(Showcase.Dashboard.Client.MapPage).Assembly)
   .RequireAuthorization();
// What the map asks the dashboard for.
app.MapTelemetryRelay();
app.MapLaunchPadHealthChecks();

await app.RunAsync();
