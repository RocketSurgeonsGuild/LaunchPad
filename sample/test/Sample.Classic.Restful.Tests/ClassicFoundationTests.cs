using System.Net;

using Sample.Classic.Restful.Tests.Helpers;

namespace Sample.Classic.Restful.Tests;

public class ClassicFoundationTests : WebAppFixtureTest
{
    [Test]
    public async Task Starts()
    {
        var response = await AlbaHost.Server.CreateClient().GetAsync("/", TestContext.CancellationToken);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.NotFound);
    }

    [Test]
    public Task OpenApiDocuments_Match_The_Official_Schema() => OpenApiSchema.Check(AlbaHost.Server.CreateClient(), AlbaHost.Services, "internal, v1", TestContext.CancellationToken);
}
