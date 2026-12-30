using System.Net;

using Sample.Scenarios;

namespace Sample.Restful.Tests;

public class FoundationTests : WebAppFixtureTest
{
    [Test]
    public async Task Starts()
    {
        var response = await AlbaHost.Server.CreateClient().GetAsync("/", TestContext.CancellationToken);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.NotFound);
    }

    [Test]
    [Arguments("/health")]
    [Arguments("/health/live")]
    [Arguments("/health/ready")]
    public async Task Answers_The_Health_Checks(string path)
    {
        var response = await AlbaHost.Server.CreateClient().GetAsync(path, TestContext.CancellationToken);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
    }

    // the documents the LaunchPad OpenAPI transformers shape: operation ids, parameter names, status codes, media types and schema ids. Each
    // audience of the version 1 operations has its own, which lists only that audience's operations.
    [Test]
    [Arguments("internal-v1")]
    [Arguments("public-v1")]
    public async Task OpenApiDocument(string name)
    {
        var response = await AlbaHost.Server.CreateClient().GetAsync($"/openapi/{name}.json", TestContext.CancellationToken);
        var document = await response.Content.ReadAsStringAsync(TestContext.CancellationToken);
        await response.StatusCode.Should().Because(document).BeEqualTo(HttpStatusCode.OK);
        // one snapshot per target framework: each ASP.NET Core release serves its own OpenAPI version (3.2 on .NET 11)
        await VerifyJson(document).UseParameters(name).UniqueForTargetFrameworkAndVersion();
    }

    [Test]
    public Task OpenApiDocuments_Match_The_Official_Schema() => OpenApiSchema.Check(AlbaHost.Server.CreateClient(), AlbaHost.Services, "internal-v1, public-v1, v1", TestContext.CancellationToken);
}
