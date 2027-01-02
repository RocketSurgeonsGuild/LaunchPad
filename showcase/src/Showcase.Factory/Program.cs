using Rocket.Surgery.LaunchPad.AspNetCore;

using Showcase.Factory;

var app = await WebApplication.CreateBuilder(args).ConfigureDovetail();
app.MapLaunchPadHealthChecks();
await app.RunAsync();
