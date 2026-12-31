using Keryx;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Authorization;

namespace Authorization.AspNetCore.Tests;

/// <summary>What the guide's owner rule and list filter let each caller do.</summary>
public class DocumentedRuleTests
{
    private const string Scopes = ";scope=payloads:read payloads:write";
    private static readonly Payload Satellite = new(Guid.Parse("0198a000-0000-7000-8000-000000000001"), "satellite", "alice");
    private static readonly Payload Telescope = new(Guid.Parse("0198a000-0000-7000-8000-000000000002"), "telescope", "bob");

    [Test]
    [Arguments("alice;sub=alice" + Scopes, "probe")]
    [Arguments("bob;sub=bob" + Scopes, "NotFound")]
    [Arguments("alice;sub=alice;scope=payloads:read", "Forbidden")]
    [Arguments(null, "Unauthorized")]
    public async Task Should_Let_The_Owner_Alone_Rename_A_Payload(string? user, string expected)
    {
        await using var app = await Start();

        await ( await app.Client(user).GetStringAsync($"/rename/{Satellite.Id}", Application.Cancellation) ).Should().BeEqualTo(expected);

        await app.Services.GetRequiredService<Payloads>()[Satellite.Id].Name.Should().BeEqualTo(expected == "probe" ? "probe" : "satellite");
    }

    [Test]
    [Arguments("alice;sub=alice" + Scopes, "satellite")]
    [Arguments("bob;sub=bob" + Scopes, "telescope")]
    [Arguments("carol;sub=carol" + Scopes, "")]
    [Arguments("alice;sub=alice", "Forbidden")]
    [Arguments(null, "Unauthorized")]
    public async Task Should_List_The_Payloads_Of_The_Caller(string? user, string expected)
    {
        await using var app = await Start();

        await ( await app.Client(user).GetStringAsync("/payloads", Application.Cancellation) ).Should().BeEqualTo(expected);
    }

    [Test]
    public async Task Should_List_Nothing_For_A_Service_That_Owns_Nothing()
    {
        await using var app = await Start();
        await using var scope = app.Services.GetRequiredService<IServiceScopeFactory>().CreateAsyncScope(new ServiceIdentity("inventory", "payloads:read"));

        await ( await List(scope.ServiceProvider.GetRequiredService<ISender>()) ).Should().BeEqualTo("");
    }

    private static Task<WebApplication> Start() =>
        Application.Start(
            static app =>
            {
                app.MapGet("/rename/{id}", Rename);
                app.MapGet("/payloads", List);
            },
            static builder => builder.Services.AddSingleton(new Payloads { [Satellite.Id] = Satellite, [Telescope.Id] = Telescope })
        );

    private static async Task<string> Rename(Guid id, ISender sender)
    {
        var answer = ( await sender.Send(new RenamePayload.Request(id, "probe"), Application.Cancellation) ).Value!;
        return answer is Payload payload ? payload.Name : answer.GetType().Name;
    }

    private static async Task<string> List(ISender sender)
    {
        var answer = ( await sender.Send(new ListPayloads.Request(), Application.Cancellation) ).Value!;
        return answer is IReadOnlyList<Payload> payloads ? string.Join(", ", payloads.Select(static payload => payload.Name)) : answer.GetType().Name;
    }
}
