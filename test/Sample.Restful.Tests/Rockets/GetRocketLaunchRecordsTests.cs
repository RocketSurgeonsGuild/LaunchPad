using System.Net;
using System.Text.Json;

using Sample.Restful.Tests.Helpers;

namespace Sample.Restful.Tests.Rockets;

// A stream has no response to answer with, so the operation throws for a failure when its first item is asked for: that is while the result
// is written, where the exception handler answers it as problem details.
public class GetRocketLaunchRecordsTests : WebAppFixtureTest
{
    [Test]
    public async Task Should_Answer_Not_Found_For_A_Missing_Rocket()
    {
        var id = Guid.NewGuid();
        var response = await AlbaHost.Server.CreateClient().GetAsync(new Uri($"/v1/rocket/{id}/launch-records", UriKind.Relative), TestContext.CancellationToken);

        await response.StatusCode.Should().Because(await response.Content.ReadAsStringAsync(TestContext.CancellationToken)).BeEqualTo(HttpStatusCode.NotFound);
        await response.Content.Headers.ContentType!.MediaType.Should().BeEqualTo("application/problem+json");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.CancellationToken));
        await document.RootElement.GetProperty("status").GetInt32().Should().BeEqualTo(404);
        await document.RootElement.GetProperty("detail").GetString().Should().BeEqualTo($"Rocket {id} was not found");
    }
}
