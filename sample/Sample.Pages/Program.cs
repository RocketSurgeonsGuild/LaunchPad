using Rocket.Surgery.LaunchPad.AspNetCore;

using Sample.Pages;
using Sample.SignIn;

var builder = WebApplication.CreateBuilder(args);
// Every page about rockets sends requests that need a user, so whoever isn't signed in goes to the sign-in page first.
builder.Services.AddRazorPages(static options => options.Conventions.AuthorizeFolder("/Rockets"));
builder.Services.AddControllersWithViews();
// Whoever opens the application signs in by name. The page for it is there in Development only.
builder.Services.AddSignIn();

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

app.MapLaunchPadHealthChecks();
app.MapRazorPages();

await app.RunAsync();

namespace Sample.Pages
{
    public partial class Program;
}
