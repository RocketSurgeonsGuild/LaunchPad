using System.Net;

using Sample.Testing;

namespace Sample.Classic.Restful.Tests;

public class ClassicFoundationTests : WebAppFixtureTest<Program>
{
    [Test]
    public async Task Starts()
    {
        var response = await CreateClient().GetAsync("/", TestContext.CancellationToken);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.NotFound);
    }

    [Test]
    public Task OpenApiDocuments_Match_The_Official_Schema() => OpenApiSchema.Check(CreateClient(), AlbaHost.Services, "internal, v1", TestContext.CancellationToken);
}
