using System.Net;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;

using Sample.Core;
using Sample.Core.Domain;
using Sample.Minimal.Tests.Helpers;

using RocketType = Sample.Minimal.Tests.Client.RocketType;

namespace Sample.Minimal.Tests.LaunchRecords;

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
        await Seed(100);

        var page = await Client.ListLaunchRecords(RocketType.FalconHeavy, null, null);

        await page.Items.Should().HaveCount(3);
    }

    [Test]
    public async Task Should_Answer_A_Page_And_Link_The_Pages_Around_It()
    {
        await Seed();

        using var http = AlbaHost.Server.CreateClient();
        using var response = await http.GetAsync("/v1/launch-records?page=1&pageSize=4", TestContext.CancellationToken);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        var page = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.CancellationToken);
        await page.GetProperty("items").GetArrayLength().Should().BeEqualTo(4);
        await page.GetProperty("totalCount").GetInt64().Should().BeEqualTo(10);
        await string.Join(", ", response.Headers.GetValues("Link")).Should().BeEqualTo(
            "</v1/launch-records?page=1&pageSize=4>; rel=\"first\", "
          + "</v1/launch-records?page=2&pageSize=4>; rel=\"next\", </v1/launch-records?page=3&pageSize=4>; rel=\"last\""
        );
    }

    // Ten launch records of three rockets; with the seed 100, three of them are of a Falcon Heavy.
    private async Task Seed(int? seed = null)
    {
        await using var scope = ServiceProvider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
        var rocketFaker = new RocketFaker();
        if (seed is { } value) rocketFaker.UseSeed(value);
        var rockets = rocketFaker.Generate(3);
        var recordFaker = new LaunchRecordFaker(rockets);
        if (seed is { } same) recordFaker.UseSeed(same);
        context.AddRange(rockets);
        context.AddRange(recordFaker.Generate(10));
        await context.SaveChangesAsync(TestContext.CancellationToken);
    }
}
