using System.Net;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;

using Sample.Core;
using Sample.Core.Domain;

using RocketType = Sample.Core.Domain.RocketType;

namespace Sample.Scenarios.LaunchRecords;

/// <summary>The launch records one page at a time: each page links the pages around it with an RFC 8288 Link header.</summary>
public class ListLaunchRecordsTests : WebAppFixtureTest
{
    [Test]
    public async Task Should_List_LaunchRecords()
    {
        await Seed();

        var page = await Client.ListLaunchRecords(null, null, null);

        await page.Items.Should().HaveCount(10);
        await page.TotalCount.Should().BeEqualTo(10);
    }

    [Test]
    public async Task Should_List_Specific_Kinds_Of_LaunchRecords()
    {
        var records = await Seed(100);

        var page = await Client.ListLaunchRecords(HttpRocketType.FalconHeavy, null, null);

        var heavy = records.Where(static record => record.Rocket.Type == RocketType.FalconHeavy).Select(static record => record.Id.Value).ToArray();
        await heavy.Length.Should().BeBetween(1, 9);
        await page.Items.Select(static record => record.Id).Should().BeEquivalentTo(heavy);
    }

    [Test]
    public async Task Should_Answer_A_Page_And_Link_The_Pages_Around_It()
    {
        await Seed();

        using var http = AlbaHost.Server.CreateClient();
        using var response = await http.GetAsync($"{LaunchRecords}?page=1&pageSize=4", TestContext.CancellationToken);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        var page = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.CancellationToken);
        await page.GetProperty("items").GetArrayLength().Should().BeEqualTo(4);
        await page.GetProperty("totalCount").GetInt64().Should().BeEqualTo(10);
        await string.Join(", ", response.Headers.GetValues("Link")).Should().BeEqualTo(
            $"<{LaunchRecords}?page=1&pageSize=4>; rel=\"first\", "
          + $"<{LaunchRecords}?page=2&pageSize=4>; rel=\"next\", <{LaunchRecords}?page=3&pageSize=4>; rel=\"last\""
        );
    }

    [Test]
    [Arguments("page=0", "Page")]
    [Arguments("pageSize=0", "PageSize")]
    [Arguments("pageSize=101", "PageSize")]
    public async Task Should_Reject_A_Page_Out_Of_Range(string query, string property)
    {
        using var http = AlbaHost.Server.CreateClient();
        using var response = await http.GetAsync($"{LaunchRecords}?{query}", TestContext.CancellationToken);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.UnprocessableEntity);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.CancellationToken);
        await problem.GetProperty("errors").EnumerateObject().Select(static error => error.Name).Should().BeEquivalentTo([property]);
    }

    // Ten launch records of three rockets; with the seed 100, some of them are of a Falcon Heavy.
    private async Task<IReadOnlyList<LaunchRecord>> Seed(int seed = 1701)
    {
        await using var scope = ServiceProvider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
        var rockets = new RocketFaker().UseSeed(seed).Generate(3);
        context.AddRange(rockets);
        // a seed of their own, or the first record would have the ID of the first rocket
        var records = new LaunchRecordFaker(rockets).UseSeed(seed + 1).Generate(10);
        context.AddRange(records);
        await context.SaveChangesAsync(TestContext.CancellationToken);
        return records;
    }
}
