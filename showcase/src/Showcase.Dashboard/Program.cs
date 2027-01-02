using Rocket.Surgery.LaunchPad.AspNetCore;

using Showcase.Dashboard;
using Showcase.Dashboard.Components;
using Showcase.Dashboard.Identity;
using Showcase.Dashboard.Services;
using Showcase.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

// Blazor Server: the pages run here, beside the clients of the three services, and the browser gets what they render.
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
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
app.MapRazorComponents<App>().AddInteractiveServerRenderMode().RequireAuthorization();
app.MapLaunchPadHealthChecks();

await app.RunAsync();
