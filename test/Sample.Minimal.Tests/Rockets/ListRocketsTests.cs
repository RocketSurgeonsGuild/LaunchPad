using System.Net;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;

using Sample.Core;
using Sample.Core.Domain;
using Sample.Minimal.Tests.Helpers;

using RocketType = Sample.Minimal.Tests.Client.RocketType;

namespace Sample.Minimal.Tests.Rockets;

/// <summary>The rockets one page at a time: each page links the pages around it with an RFC 8288 Link header.</summary>
public class ListRocketsTests : WebAppFixtureTest
{
    [Test]
    public async Task Should_List_Rockets()
    {
        await Seed(new RocketFaker().Generate(10));

        var page = await Client.ListRockets(null, null, null);

        await page.Items.Should().HaveCount(10);
        await page.TotalCount.Should().BeEqualTo(10);
    }

    [Test]
    public async Task Should_List_Specific_Kinds_Of_Rockets()
    {
        await Seed(new RocketFaker().UseSeed(100).Generate(10));

        var page = await Client.ListRockets(RocketType.AtlasV, null, null);

        await page.Items.Should().HaveCount(5);
        await page.TotalCount.Should().BeEqualTo(5);
    }

    [Test]
    public async Task Should_Answer_A_Page_And_Link_The_Pages_Around_It()
    {
        await Seed(new RocketFaker().Generate(7));

        using var http = AlbaHost.Server.CreateClient();
        using var response = await http.GetAsync("/v1/rockets?page=2&pageSize=3", TestContext.CancellationToken);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        var page = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.CancellationToken);
        await page.GetProperty("items").GetArrayLength().Should().BeEqualTo(3);
        await page.GetProperty("totalCount").GetInt64().Should().BeEqualTo(7);
        await string.Join(", ", response.Headers.GetValues("Link")).Should().BeEqualTo(
            "</v1/rockets?page=1&pageSize=3>; rel=\"first\", </v1/rockets?page=1&pageSize=3>; rel=\"prev\", "
          + "</v1/rockets?page=3&pageSize=3>; rel=\"next\", </v1/rockets?page=3&pageSize=3>; rel=\"last\""
        );
    }

    [Test]
    public async Task Should_Reject_A_Page_Size_Out_Of_Range()
    {
        using var http = AlbaHost.Server.CreateClient();
        using var response = await http.GetAsync("/v1/rockets?pageSize=500", TestContext.CancellationToken);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.UnprocessableEntity);
    }

    private async Task Seed(IEnumerable<ReadyRocket> rockets)
    {
        await using var scope = ServiceProvider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
        context.AddRange(rockets);
        await context.SaveChangesAsync(TestContext.CancellationToken);
    }
}
