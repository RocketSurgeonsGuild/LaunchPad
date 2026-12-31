using System.Net;

using Alba;

using HotChocolate.Execution;

using Rocket.Surgery.LaunchPad.AspNetCore.Testing;

using Sample.Core.Domain;
using Sample.Graphql.Tests.Helpers;
using Sample.Testing;

namespace Sample.Graphql.Tests;

public class FoundationTests() : LoggerTest<TestRecord>(TestRecord.Create())
{
    [Test]
    public async Task Starts()
    {
        await using var host = await AlbaHost.For<Program>(
            new LaunchPadExtension<FoundationTests>(CreateLoggerFactory()),
            new GraphQlExtension(),
            new SqliteExtension<RocketDbContext>()
        );
        var response = await host.Server.CreateClient().GetAsync("/graphql/index.html", TestContext.CancellationToken);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
    }

    [Test]
    public async Task Starts_Without_The_Test_Services()
    {
        // LaunchPadExtension and GraphQlExtension register services (HTTP logging among them) the sample has to register itself when it
        // runs; the database stands in for the one the sample only registers live
        await using var host = await AlbaHost.For<Program>(new SqliteExtension<RocketDbContext>());
        var response = await host.Server.CreateClient().GetAsync("/graphql/index.html", TestContext.CancellationToken);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
    }

    [Test]
    public async Task OpenApiDocuments_Match_The_Official_Schema()
    {
        await using var host = await AlbaHost.For<Program>(new SqliteExtension<RocketDbContext>());
        await OpenApiSchema.Check(host.Server.CreateClient(), host.Services, "v1", TestContext.CancellationToken);
    }

    [Test]
    public async Task GraphqlSchema()
    {
        await using var host = await AlbaHost.For<Program>(
            new LaunchPadExtension<FoundationTests>(CreateLoggerFactory()),
            new GraphQlExtension(),
            new SqliteExtension<RocketDbContext>()
        );
        var exeuctor = await host.Services.GetRequestExecutorAsync(cancellationToken: TestContext.CancellationToken);
        await Verify(exeuctor.Schema.ToString(), "txt");
    }
}
