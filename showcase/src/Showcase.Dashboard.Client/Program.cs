using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

using Showcase.Dashboard.Client;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// The page's one client: the dashboard it came from. The browser sends the sign-in cookie with each request by itself.
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<PositionStream>();

var host = await builder.ConfigureDovetail();
await host.RunAsync();
