using System.Net;

using Idempotency.Tests;

using Keryx;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Authorization.AspNetCore.Tests;

/// <summary>A service identity and idempotency keys where an HTTP request, and so a user, is around.</summary>
public class BackgroundWorkTests
{
    [Test]
    public async Task Should_Send_As_The_Service_And_Not_As_The_User_Of_The_Request()
    {
        await using var app = await Application.Start(
            app => app.MapGet(
                "/who",
                async (IServiceScopeFactory scopes) =>
                {
                    await using var service = scopes.CreateAsyncScope(new ServiceIdentity("launch-watcher", "rockets:write"));
                    await using var within = service.ServiceProvider.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope();
                    var launched = await service.ServiceProvider.GetRequiredService<ISender>().Send(new LaunchRocket.Request());
                    var nobody = await within.ServiceProvider.GetRequiredService<ISender>().Send(new WhoAmI.Request());
                    return $"{launched.Text()}, {nobody.Text()}";
                }
            )
        );
        // The provider of the package says the same as the check, or the answer would name both.
        foreach (var user in new[] { Application.Bob, null })
        {
            await ( await app.Client(user).GetStringAsync("/who", Application.Cancellation) ).Should().BeEqualTo("launch-watcher, Unauthorized");
        }
    }

    [Test]
    public async Task Should_Refuse_Background_Work_That_Names_No_Service()
    {
        await using var app = await Application.Start(_ => { });
        await using var scope = app.Services.CreateAsyncScope();
        await ( await scope.ServiceProvider.GetRequiredService<ISender>().Send(new LaunchRocket.Request()) ).Text().Should().BeEqualTo("Unauthorized");
    }

    [Test]
    public async Task Should_Keep_The_Stored_Answers_Of_Users_Apart()
    {
        var store = new RecordingStore();
        await using var app = await Application.Start(
            app =>
            {
                app.MapGet("/save", async (ISender sender) => await Saved(sender));
                // In a scope that isn't the request's, whose HttpContext is around all the same.
                app.MapGet(
                    "/elsewhere",
                    async (IServiceScopeFactory scopes) =>
                    {
                        await using var scope = scopes.CreateAsyncScope();
                        return await Saved(scope.ServiceProvider.GetRequiredService<ISender>());
                    }
                );
            },
            builder => builder.Services.AddSingleton<IIdempotencyStore>(store)
        );
        const string alice = "alice;sub=alice-id";
        const string bob = "bob;sub=bob-id";

        var hers = await Get("/save", alice);
        await hers.Should().StartWith("alice ");
        await ( await Get("/save", bob) ).Should().StartWith("bob ");
        await ( await Get("/save", alice) ).Should().BeEqualTo(hers);
        var nobodys = await Get("/save", null);
        await nobodys.Should().StartWith("nobody ");
        await ( await Get("/save", null) ).Should().BeEqualTo(nobodys);

        // Nothing says who the caller of the other scope is, so it is neither the user's nor nobody's.
        foreach (var user in new[] { alice, bob, null })
        {
            using var response = await app.Client(user).GetAsync("/elsewhere", Application.Cancellation);
            await response.StatusCode.Should().BeEqualTo(HttpStatusCode.InternalServerError);
        }

        await store.Entries.Count.Should().BeEqualTo(3);

        Task<string> Get(string path, string? user) => app.Client(user).GetStringAsync(path, Application.Cancellation);

        static async Task<string> Saved(ISender sender) =>
            ( await sender.Send(new SaveNote.Request("Ready to launch") { IdempotencyKey = new("note-1"), }) ).Value is Note note ? $"{note.By} {note.Id}" : "something else";
    }
}
