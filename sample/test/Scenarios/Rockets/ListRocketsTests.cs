using System.Net;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;

using Sample.Core;
using Sample.Core.Domain;

namespace Sample.Scenarios.Rockets;

/// <summary>The rockets one page at a time: each page links the pages around it with an RFC 8288 Link header.</summary>
public class ListRocketsTests : WebAppFixtureTest
{
    [Test]
    public async Task Should_List_Rockets()
    {
        await Seed(new RocketFaker().UseSeed(1701).Generate(10));

        var page = await Client.ListRockets(null, null, null);

        await page.Items.Should().HaveCount(10);
        await page.TotalCount.Should().BeEqualTo(10);
    }

    [Test]
    public async Task Should_List_Specific_Kinds_Of_Rockets()
    {
        await Seed(new RocketFaker().UseSeed(100).Generate(10));

        var page = await Client.ListRockets(HttpRocketType.AtlasV, null, null);

        await page.Items.Should().HaveCount(5);
        await page.TotalCount.Should().BeEqualTo(5);
    }

    [Test]
    public async Task Should_Answer_A_Page_And_Link_The_Pages_Around_It()
    {
        await Seed(new RocketFaker().UseSeed(1701).Generate(7));

        using var http = AlbaHost.Server.CreateClient();
        using var response = await http.GetAsync($"{Rockets}?page=2&pageSize=3", TestContext.CancellationToken);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        var page = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.CancellationToken);
        await page.GetProperty("items").GetArrayLength().Should().BeEqualTo(3);
        await page.GetProperty("totalCount").GetInt64().Should().BeEqualTo(7);
        await string.Join(", ", response.Headers.GetValues("Link")).Should().BeEqualTo(
            $"<{Rockets}?page=1&pageSize=3>; rel=\"first\", <{Rockets}?page=1&pageSize=3>; rel=\"prev\", "
          + $"<{Rockets}?page=3&pageSize=3>; rel=\"next\", <{Rockets}?page=3&pageSize=3>; rel=\"last\""
        );
    }

    [Test]
    public async Task Should_Answer_No_Rockets_For_A_Page_Far_Behind_The_Last()
    {
        await Seed(new RocketFaker().UseSeed(1701).Generate(3));

        var page = await Client.ListRockets(null, int.MaxValue, 100);

        await page.Items.Should().BeEmpty();
        await page.Page.Should().BeEqualTo(int.MaxValue);
        await page.TotalCount.Should().BeEqualTo(3);
    }

    [Test]
    [Arguments("page=0", "Page")]
    [Arguments("pageSize=0", "PageSize")]
    [Arguments("pageSize=101", "PageSize")]
    public async Task Should_Reject_A_Page_Out_Of_Range(string query, string property)
    {
        using var http = AlbaHost.Server.CreateClient();
        using var response = await http.GetAsync($"{Rockets}?{query}", TestContext.CancellationToken);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.UnprocessableEntity);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.CancellationToken);
        await problem.GetProperty("errors").EnumerateObject().Select(static error => error.Name).Should().BeEquivalentTo([property]);
    }

    private async Task Seed(IEnumerable<ReadyRocket> rockets)
    {
        await using var scope = ServiceProvider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
        context.AddRange(rockets);
        await context.SaveChangesAsync(TestContext.CancellationToken);
    }
}
