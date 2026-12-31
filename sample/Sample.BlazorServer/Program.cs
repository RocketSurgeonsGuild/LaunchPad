using Microsoft.AspNetCore.Components.Authorization;

using Rocket.Surgery.LaunchPad.AspNetCore;

using Sample.BlazorServer;
using Sample.BlazorServer.Data;
using Sample.SignIn;

var builder = WebApplication.CreateBuilder(args);

// The page every component runs in. With it the whole application needs a user.
builder.Services.AddRazorPages(static options => options.Conventions.AuthorizePage("/_Host"));
builder.Services.AddServerSideBlazor();
builder.Services.AddSingleton<WeatherForecastService>();
// Whoever opens the application signs in by name. The page for it is there in Development only.
builder.Services.AddSignIn();
// A page that stays open keeps its user, whatever became of the cookie, until this one says that the time of the sign-in is up.
builder.Services.AddScoped<AuthenticationStateProvider, SignInRevalidation>();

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

app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();
app.MapBlazorHub().RequireAuthorization();
app.MapFallbackToPage("/_Host");

await app.RunAsync();

namespace Sample.BlazorServer
{
    public partial class Program;
}
