using System.Net;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;

using Sample.Classic.Restful.Tests.Helpers;
using Sample.Core;
using Sample.Core.Domain;

namespace Sample.Classic.Restful.Tests.LaunchRecords;

/// <summary>The launch records one page at a time: each page links the pages around it with an RFC 8288 Link header.</summary>
public class ListLaunchRecordsTests : WebAppFixtureTest
{
    [Test]
    public async Task Should_Answer_A_Page_And_Link_The_Pages_Around_It()
    {
        await using (var scope = ServiceProvider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            var rockets = new RocketFaker().Generate(3);
            context.AddRange(rockets);
            context.AddRange(new LaunchRecordFaker(rockets).Generate(10));
            await context.SaveChangesAsync(TestContext.CancellationToken);
        }

        using var http = AlbaHost.Server.CreateClient();
        using var response = await http.GetAsync("/launchrecord?page=2&pageSize=4", TestContext.CancellationToken);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        var page = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.CancellationToken);
        await page.GetProperty("items").GetArrayLength().Should().BeEqualTo(4);
        await page.GetProperty("totalCount").GetInt64().Should().BeEqualTo(10);
        await string.Join(", ", response.Headers.GetValues("Link")).Should().BeEqualTo(
            "</launchrecord?page=1&pageSize=4>; rel=\"first\", </launchrecord?page=1&pageSize=4>; rel=\"prev\", "
          + "</launchrecord?page=3&pageSize=4>; rel=\"next\", </launchrecord?page=3&pageSize=4>; rel=\"last\""
        );
    }
}
