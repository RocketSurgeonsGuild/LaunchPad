using System.Net;

using Sample.Pages.Tests.Helpers;

namespace Sample.Pages.Tests;

public class FoundationTests : WebAppFixtureTest
{
    [Test]
    public async Task Starts()
    {
        var response = await AlbaHost.Server.CreateClient().GetAsync("/", TestContext.CancellationToken);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
    }

    [Test]
    public Task OpenApiDocuments_Match_The_Official_Schema() => OpenApiSchema.Check(AlbaHost.Server.CreateClient(), AlbaHost.Services, "v1", TestContext.CancellationToken);
}
