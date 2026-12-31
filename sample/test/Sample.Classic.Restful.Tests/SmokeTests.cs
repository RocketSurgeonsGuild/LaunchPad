using System.Net;
using System.Text.Json;

using Sample.Testing;

namespace Sample.Classic.Restful.Tests;

/// <summary>
///     The controllers answer under the routes their own <c>[Route]</c> gives them. What LaunchPad does over HTTP is proved by its functional
///     tests, and what the operations of the samples do by the scenarios that Sample.Minimal and Sample.Restful share.
/// </summary>
public class SmokeTests : WebAppFixtureTest<Program>
{
    [Test]
    public async Task Should_Create_A_Rocket_And_Read_It()
    {
        using var http = AlbaHost.Server.CreateClient();

        using var created = await Create(http, "12345678901234");
        await created.StatusCode.Should().BeEqualTo(HttpStatusCode.Created);
        var id = ( await created.Content.ReadFromJsonAsync<JsonElement>(TestContext.CancellationToken) ).GetProperty("id").GetGuid();
        var rocket = await http.GetFromJsonAsync<JsonElement>($"/rocket/{id}", TestContext.CancellationToken);

        await rocket.GetProperty("sn").GetString().Should().BeEqualTo("12345678901234");
    }

    [Test]
    public async Task Should_Link_The_Pages_Under_The_Route_Of_The_Controller()
    {
        using var http = AlbaHost.Server.CreateClient();
        foreach (var number in (string[])["11111111111111", "22222222222222", "33333333333333"]) ( await Create(http, number) ).Dispose();

        using var response = await http.GetAsync("/rocket?page=2&pageSize=2", TestContext.CancellationToken);

        var page = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.CancellationToken);
        await page.GetProperty("items").EnumerateArray().Select(rocket => rocket.GetProperty("sn").GetString()).Should().BeEquivalentTo(["33333333333333"]);
        await string.Join(", ", response.Headers.GetValues("Link")).Should().BeEqualTo(
            "</rocket?page=1&pageSize=2>; rel=\"first\", </rocket?page=1&pageSize=2>; rel=\"prev\", </rocket?page=2&pageSize=2>; rel=\"last\""
        );
    }

    [Test]
    public async Task Should_Say_What_Is_Wrong_With_A_Rejected_Request()
    {
        using var http = AlbaHost.Server.CreateClient();

        using var response = await Create(http, "short");

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.UnprocessableEntity);
        var errors = ( await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.CancellationToken) ).GetProperty("errors");
        await errors.GetProperty("SerialNumber")[0].GetProperty("code").GetString().Should().BeEqualTo("MinLength");
    }

    private async Task<HttpResponseMessage> Create(HttpClient http, string serialNumber) =>
        await http.PostAsJsonAsync("/rocket", new { serialNumber, type = "Falcon9" }, TestContext.CancellationToken);
}
