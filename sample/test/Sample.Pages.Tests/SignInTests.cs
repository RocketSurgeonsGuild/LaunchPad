using System.Globalization;
using System.Net;
using System.Security.Claims;
using System.Text.RegularExpressions;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;

using Sample.SignIn;
using Sample.Testing;

namespace Sample.Pages.Tests;

/// <summary>The page that stands in for an identity provider in Development.</summary>
public partial class SignInTests : WebAppFixtureTest<Program>
{
    [Test]
    public async Task Should_Send_A_Visitor_Back_Once_Signed_In()
    {
        using var http = AlbaHost.Server.CreateClient();
        using var refused = await http.GetAsync("/Rockets", TestContext.CancellationToken);

        using var signedIn = await SignIn(http, refused.Headers.Location!.PathAndQuery, mayChange: true);

        await signedIn.StatusCode.Should().BeEqualTo(HttpStatusCode.Redirect);
        await signedIn.Headers.Location!.ToString().Should().BeEqualTo("/Rockets");
        using var list = await Get(http, "/Rockets", signedIn);
        await list.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        using var form = await Get(http, "/Rockets/Create", signedIn);
        await form.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
    }

    [Test]
    [Arguments("https://example.com/")]
    [Arguments("//example.com/")]
    public async Task Should_Send_Nobody_To_Another_Site(string returnUrl)
    {
        using var http = AlbaHost.Server.CreateClient();

        using var signedIn = await SignIn(http, $"/sign-in?ReturnUrl={Uri.EscapeDataString(returnUrl)}", mayChange: true);

        await signedIn.StatusCode.Should().BeEqualTo(HttpStatusCode.Redirect);
        await signedIn.Headers.Location!.ToString().Should().BeEqualTo("/");
    }

    [Test]
    [Arguments("Create")]
    [Arguments("Edit/{0}")]
    [Arguments("Delete/{0}")]
    public async Task Should_Let_A_User_Who_May_Only_Read_Change_Nothing(string page)
    {
        var id = await SampleData.CreateRocket(ServiceProvider, "12345678901234", TestContext.CancellationToken);
        var path = "/Rockets/" + string.Format(CultureInfo.InvariantCulture, page, id);
        using var http = AlbaHost.Server.CreateClient();
        using var signedIn = await SignIn(http, "/sign-in", mayChange: false);
        using var view = await Get(http, $"/Rockets/View/{id}", signedIn);
        await view.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);

        using var form = await Get(http, path, signedIn);
        await form.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        using var answer = await Post(http, path, form, signedIn, new("Model.Type", "Falcon9"), new("Model.SerialNumber", "43210987654321"));

        await answer.StatusCode.Should().BeEqualTo(HttpStatusCode.Redirect);
        await answer.Headers.Location!.AbsolutePath.Should().BeEqualTo("/sign-in");
        using var after = await Get(http, "/Rockets", signedIn);
        await ( await Read(after) ).Should().Contain("12345678901234").And.NotContain("43210987654321");
    }

    [Test]
    public async Task Should_End_The_Sign_In_When_The_User_Signs_Out()
    {
        using var http = AlbaHost.Server.CreateClient();
        using var signedIn = await SignIn(http, "/sign-in", mayChange: true);

        using var page = await Get(http, "/sign-in", signedIn);
        using var signedOut = await Post(http, "/sign-in?handler=SignOut", page, signedIn);

        await ( await Read(page) ).Should().Contain("You are signed in as Alice.");
        await signedOut.StatusCode.Should().BeEqualTo(HttpStatusCode.Redirect);
        await Cookies(signedOut).Should().Contain(static cookie => cookie.EndsWith('='));
    }

    [Test]
    public async Task Should_Be_There_In_Development_Only()
    {
        var environment = IHostEnvironment.Mock();
        environment.EnvironmentName.Returns(Environments.Production);
        var page = new SignInModel(environment.Object) { Name = "Alice" };

        await page.OnGet().Should().BeOfType(typeof(NotFoundResult));
        await page.OnPost().Should().BeOfType(typeof(NotFoundResult));
    }

    [Test]
    [Arguments("1800000000", 0, true)]
    [Arguments("1800000000", 479, true)]
    [Arguments("1800000000", 480, false)]
    [Arguments(null, 0, false)]
    [Arguments("yesterday", 0, false)]
    public async Task Should_Last_Eight_Hours(string? signedInAt, int minutes, bool expected)
    {
        Claim[] claims = signedInAt is null ? [] : [new(SignInModel.SignedInAt, signedInAt)];

        await SignInModel.StillLasts(new(new ClaimsIdentity(claims, "test")), DateTimeOffset.FromUnixTimeSeconds(1800000000).AddMinutes(minutes)).Should().BeEqualTo(expected);
    }

    private async Task<HttpResponseMessage> SignIn(HttpClient http, string path, bool mayChange)
    {
        using var page = await http.GetAsync(path, TestContext.CancellationToken);
        return await Post(http, path, page, null, new("Name", "Alice"), new("MayChange", mayChange ? "true" : "false"));
    }

    // As a browser does: with the hidden fields of the page, its cookie and the one of the sign-in.
    private async Task<HttpResponseMessage> Post(HttpClient http, string path, HttpResponseMessage page, HttpResponseMessage? signedIn, params KeyValuePair<string, string>[] fields)
    {
        var hidden = HiddenInputs().Matches(await Read(page))
                                   .Select(static match => new KeyValuePair<string, string>(match.Groups["name"].Value, WebUtility.HtmlDecode(match.Groups["value"].Value)))
                                   .Where(field => fields.All(given => given.Key != field.Key))
                                   .DistinctBy(static field => field.Key);
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = new FormUrlEncodedContent([.. hidden, .. fields]) };
        request.Headers.Add("Cookie", string.Join("; ", [.. Cookies(page), .. Cookies(signedIn)]));
        return await http.SendAsync(request, TestContext.CancellationToken);
    }

    private async Task<HttpResponseMessage> Get(HttpClient http, string path, HttpResponseMessage signedIn)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("Cookie", string.Join("; ", Cookies(signedIn)));
        return await http.SendAsync(request, TestContext.CancellationToken);
    }

    private static IEnumerable<string> Cookies(HttpResponseMessage? response) =>
        response is { } && response.Headers.TryGetValues("Set-Cookie", out var cookies) ? cookies.Select(static cookie => cookie.Split(';')[0]) : [];

    private Task<string> Read(HttpResponseMessage response) => response.Content.ReadAsStringAsync(TestContext.CancellationToken);

    [GeneratedRegex("""<input(?=[^>]*type="hidden")(?=[^>]*name="(?<name>[^"]+)")[^>]*value="(?<value>[^"]*)""")]
    private static partial Regex HiddenInputs();
}
