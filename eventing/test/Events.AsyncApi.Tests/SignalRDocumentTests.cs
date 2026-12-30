using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Events.AsyncApi.Tests;

/// <summary>
///     The document of an event host over SignalR tells a client where the hub is, which of its methods each event calls, the two arguments of
///     that method, and the protocols it can speak.
/// </summary>
public class SignalRDocumentTests
{
    // Of the hub alone, and with an event that is on a server-sent events host too.
    [Test]
    [Arguments("private-v3")]
    [Arguments("internal-v3")]
    public async Task Should_Describe_The_Events_Of_A_Hub(string name)
    {
        await using var app = await Application.Start();

        var document = await app.Document(name);

        await AsyncApiSchema.Errors(document).Should().BeEmpty();
        await VerifyJson(document).UseParameters(name);
    }

    // Only the running application knows, whether it adds the protocol before its event hosts or after them.
    [Test]
    public async Task Should_Name_MessagePack_Only_When_The_Application_Adds_It()
    {
        await using var json = await Application.Start();
        await using var both = await Application.Start(static builder => builder.Services.AddSignalR().AddMessagePackProtocol());

        await ( await Protocols(json) ).Should().BeEqualTo("""["json"]""");
        await ( await Protocols(both) ).Should().BeEqualTo("""["json","messagepack"]""");
        // The one application says nothing of the other.
        await ( await Protocols(json) ).Should().BeEqualTo("""["json"]""");
        await AsyncApiSchema.Errors(await both.Document("internal-v3")).Should().BeEmpty();
    }

    // The two endpoints of a hub are one channel: a client negotiates by itself.
    [Test]
    public async Task Should_Use_The_Route_The_Hub_Is_Mapped_To()
    {
        await using var app = await Application.Start(map: static app => app.MapGroup("/pads/{pad:int}").MapPadUpdates());

        var document = await app.Read("private-v3");

        await AsyncApiSchema.Errors(document.ToJsonString()).Should().BeEmpty();
        await document["channels"]!.AsObject().Select(static z => $"{z.Key} {z.Value!["address"]}").Should().BeEquivalentTo(["PadUpdates /pads/{pad}/events/pad-updates"]);
    }

    [Test]
    public async Task Should_Leave_Out_A_Hub_The_Application_Does_Not_Map()
    {
        await using var app = await Application.Start(map: static app => app.MapPadLogEvents());

        await ( await app.Document("internal-v3") ).Should().NotContain("PadUpdates");
    }

    private static async Task<string> Protocols(WebApplication app) =>
        ( await app.Read("private-v3") )["channels"]!["PadUpdates"]!["bindings"]!["x-signalr"]!["protocols"]!.ToJsonString();
}
