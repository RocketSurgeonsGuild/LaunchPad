using System.Net;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;

using Sample.Classic.Restful.Tests.Helpers;
using Sample.Core;
using Sample.Core.Domain;

namespace Sample.Classic.Restful.Tests.Rockets;

/// <summary>The rockets one page at a time: each page links the pages around it with an RFC 8288 Link header.</summary>
public class ListRocketsTests : WebAppFixtureTest
{
    [Test]
    public async Task Should_Answer_A_Page_And_Link_The_Pages_Around_It()
    {
        await using (var scope = ServiceProvider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            context.AddRange(new RocketFaker().Generate(7));
            await context.SaveChangesAsync(TestContext.CancellationToken);
        }

        using var http = AlbaHost.Server.CreateClient();
        using var response = await http.GetAsync("/rocket?page=3&pageSize=3", TestContext.CancellationToken);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        var page = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.CancellationToken);
        await page.GetProperty("items").GetArrayLength().Should().BeEqualTo(1);
        await page.GetProperty("totalCount").GetInt64().Should().BeEqualTo(7);
        await string.Join(", ", response.Headers.GetValues("Link")).Should().BeEqualTo(
            "</rocket?page=1&pageSize=3>; rel=\"first\", </rocket?page=2&pageSize=3>; rel=\"prev\", </rocket?page=3&pageSize=3>; rel=\"last\""
        );
    }

    [Test]
    public async Task Should_Reject_A_Page_Size_Out_Of_Range()
    {
        using var http = AlbaHost.Server.CreateClient();
        using var response = await http.GetAsync("/rocket?pageSize=0", TestContext.CancellationToken);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.UnprocessableEntity);
    }
}
