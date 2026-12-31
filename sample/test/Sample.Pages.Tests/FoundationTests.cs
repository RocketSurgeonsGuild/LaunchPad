using System.Net;

using Sample.Testing;

namespace Sample.Pages.Tests;

public class FoundationTests : WebAppFixtureTest<Program>
{
    [Test]
    public async Task Starts()
    {
        var response = await CreateClient().GetAsync("/", TestContext.CancellationToken);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
    }

    [Test]
    public Task OpenApiDocuments_Match_The_Official_Schema() => OpenApiSchema.Check(CreateClient(), AlbaHost.Services, "v1", TestContext.CancellationToken);
}
