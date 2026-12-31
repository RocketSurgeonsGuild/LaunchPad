using Rocket.Surgery.LaunchPad.AspNetCore;
using Rocket.Surgery.LaunchPad.Foundation;

using Sample.BlazorServer;
using Sample.BlazorServer.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();
builder.Services.AddSingleton<WeatherForecastService>();
// The forms send an idempotency key, and nobody signs in to this application. One with users names them here.
builder.Services.AddSingleton<IIdempotencyScope, NobodySignsIn>();

var app = await builder.ConfigureDovetail();

if (builder.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseLaunchPadRequestLogging();

app.UseRouting();

app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

await app.RunAsync();

namespace Sample.BlazorServer
{
    public partial class Program;

    internal sealed class NobodySignsIn : IIdempotencyScope
    {
        public IdempotencyCaller GetCaller() => IdempotencyCaller.Anonymous;
    }
}
