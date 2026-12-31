using System.Net;
using System.Text.RegularExpressions;

using Sample.Testing;

namespace Sample.Pages.Tests.Rockets;

/// <summary>A visitor creates and edits a rocket with the forms of the pages, which carry their antiforgery token and hidden fields.</summary>
public partial class RocketFormTests : WebAppFixtureTest<Program>
{
    [Test]
    public async Task Should_Create_The_Rocket_The_Form_Is_Filled_With()
    {
        using var http = AlbaHost.Server.CreateClient();
        var form = await Open(http, "/Rockets/Create");

        using var answer = await Submit(http, form, "12345678901234");
        using var again = await Submit(http, form, "12345678901234");

        // The form has a key of its own, so the second submit is answered as the first was, and not that the serial number is taken.
        foreach (var response in (HttpResponseMessage[])[answer, again])
        {
            await response.StatusCode.Should().BeEqualTo(HttpStatusCode.Redirect);
            await response.Headers.Location!.ToString().Should().BeEqualTo("/Rockets");
        }

        await Regex.Count(await List(http), "12345678901234").Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Show_What_Is_Wrong_With_A_Field()
    {
        using var http = AlbaHost.Server.CreateClient();

        using var answer = await Submit(http, await Open(http, "/Rockets/Create"), "short");

        await answer.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await Messages(await Read(answer)).Should().BeEquivalentTo(["Model.SerialNumber: SerialNumber must be at least 10 characters long"]);
        await ( await List(http) ).Should().NotContain("short");
    }

    [Test]
    public async Task Should_Create_The_Rocket_Once_Its_Form_Is_Corrected()
    {
        await SampleData.CreateRocket(ServiceProvider, "12345678901234", TestContext.CancellationToken);
        using var http = AlbaHost.Server.CreateClient();
        var form = await Open(http, "/Rockets/Create");

        using var taken = await Submit(http, form, "12345678901234");
        var page = await Read(taken);
        using var answer = await Submit(http, form with { Page = page }, "43210987654321");

        await taken.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await page.Should().Contain("A Rocket already exists with that serial number!");
        await answer.StatusCode.Should().BeEqualTo(HttpStatusCode.Redirect);
        await ( await List(http) ).Should().Contain("43210987654321");
    }

    [Test]
    public async Task Should_Save_The_Rocket_The_Form_Is_Changed_To()
    {
        var id = await SampleData.CreateRocket(ServiceProvider, "12345678901234", TestContext.CancellationToken);
        using var http = AlbaHost.Server.CreateClient();

        using var answer = await Submit(http, await Open(http, $"/Rockets/Edit/{id}"), "43210987654321");
        var list = await List(http);

        await answer.StatusCode.Should().BeEqualTo(HttpStatusCode.Redirect);
        await list.Should().Contain("43210987654321");
        await list.Should().NotContain("12345678901234");
    }

    [Test]
    public async Task Should_Not_Save_Over_A_Rocket_That_Was_Changed_Since()
    {
        var id = await SampleData.CreateRocket(ServiceProvider, "12345678901234", TestContext.CancellationToken);
        using var http = AlbaHost.Server.CreateClient();
        var form = await Open(http, $"/Rockets/Edit/{id}");

        using var first = await Submit(http, form, "43210987654321");
        using var stale = await Submit(http, form, "99999999999999");

        await first.StatusCode.Should().BeEqualTo(HttpStatusCode.Redirect);
        await stale.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await ( await List(http) ).Should().Contain("43210987654321").And.NotContain("99999999999999");
    }

    private async Task<Form> Open(HttpClient http, string path)
    {
        using var response = await http.GetAsync(path, TestContext.CancellationToken);
        return new(path, await Read(response), [.. response.Headers.GetValues("Set-Cookie").Select(static cookie => cookie.Split(';')[0])]);
    }

    // As a browser does: with the hidden fields of the page and its cookie.
    private async Task<HttpResponseMessage> Submit(HttpClient http, Form form, string serialNumber)
    {
        var hidden = HiddenInputs().Matches(form.Page).Select(static match => new KeyValuePair<string, string>(match.Groups["name"].Value, WebUtility.HtmlDecode(match.Groups["value"].Value)));
        using var request = new HttpRequestMessage(HttpMethod.Post, form.Path)
        {
            Content = new FormUrlEncodedContent([.. hidden, new("Model.Type", "Falcon9"), new("Model.SerialNumber", serialNumber)]),
        };
        request.Headers.Add("Cookie", form.Cookies);
        return await http.SendAsync(request, TestContext.CancellationToken);
    }

    private Task<string> Read(HttpResponseMessage response) => response.Content.ReadAsStringAsync(TestContext.CancellationToken);

    private Task<string> List(HttpClient http) => http.GetStringAsync("/Rockets", TestContext.CancellationToken);

    private static IEnumerable<string> Messages(string page) => FieldMessages().Matches(page).Select(static match => $"{match.Groups["name"].Value}: {WebUtility.HtmlDecode(match.Groups["message"].Value)}");

    [GeneratedRegex("""<input(?=[^>]*type="hidden")(?=[^>]*name="(?<name>[^"]+)")[^>]*value="(?<value>[^"]*)""")]
    private static partial Regex HiddenInputs();

    [GeneratedRegex("""<span[^>]*data-valmsg-for="(?<name>[^"]+)"[^>]*>(?<message>[^<]+)</span>""")]
    private static partial Regex FieldMessages();

    private sealed record Form(string Path, string Page, IReadOnlyList<string> Cookies);
}
