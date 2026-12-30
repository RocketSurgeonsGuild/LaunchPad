using System.Net;
using System.Text.Json;

using Sample.Restful.Tests.Helpers;

namespace Sample.Restful.Tests;

// The operations validate their requests in the mediator: a rejected request answers the UnprocessableEntity case of its result, a 422 that
// lists the failures by property.
public class ValidationTests : WebAppFixtureTest
{
    [Test]
    public async Task Should_Answer_An_Invalid_Request_With_The_Failures_By_Property()
    {
        var response = await AlbaHost.Server.CreateClient().PostAsJsonAsync(
            "/v1/rocket",
            new { serialNumber = "short", type = "FalconHeavy" },
            TestContext.CancellationToken
        );

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.UnprocessableEntity);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.CancellationToken));
        var failures = document.RootElement.GetProperty("errors").GetProperty("SerialNumber");
        await failures.GetArrayLength().Should().BeEqualTo(1);
        await failures[0].GetProperty("code").GetString().Should().BeEqualTo("MinLength");
        await failures[0].GetProperty("message").GetString().Should().BeEqualTo("SerialNumber must be at least 10 characters long");
    }

    // The samples' strong IDs read the empty Guid (RejectEmpty = false): the operation's IsAssigned rule rejects it, before the handler looks it up.
    [Test]
    public async Task Should_Reject_The_Empty_Id()
    {
        var response = await AlbaHost.Server.CreateClient().GetAsync(
            new Uri($"/v1/rocket/{Guid.Empty}", UriKind.Relative),
            TestContext.CancellationToken
        );

        await response.StatusCode.Should().Because(await response.Content.ReadAsStringAsync(TestContext.CancellationToken)).BeEqualTo(HttpStatusCode.UnprocessableEntity);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.CancellationToken));
        var failures = document.RootElement.GetProperty("errors").GetProperty("Id");
        await failures.GetArrayLength().Should().BeEqualTo(1);
    }

    // A stream has no response to answer with: the mediator throws ValidationFailedException when the first item is asked for, before
    // anything is written, and the exception handler answers it as the 422 of LaunchPad's validation, with each failure's code.
    [Test]
    public async Task Should_Reject_The_Empty_Id_Of_A_Stream()
    {
        var response = await AlbaHost.Server.CreateClient().GetAsync(
            new Uri($"/v1/rocket/{Guid.Empty}/launch-records", UriKind.Relative),
            TestContext.CancellationToken
        );

        await response.StatusCode.Should().Because(await response.Content.ReadAsStringAsync(TestContext.CancellationToken)).BeEqualTo(HttpStatusCode.UnprocessableEntity);
        await response.Content.Headers.ContentType!.MediaType.Should().BeEqualTo("application/problem+json");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.CancellationToken));
        var failures = document.RootElement.GetProperty("errors").GetProperty("Id");
        await failures.GetArrayLength().Should().BeEqualTo(1);
        await failures[0].GetProperty("code").GetString().Should().BeEqualTo("Must");
    }

    [Test]
    public async Task Should_Create_A_Valid_Request()
    {
        var response = await AlbaHost.Server.CreateClient().PostAsJsonAsync(
            "/v1/rocket",
            new { serialNumber = "1234567890-valid", type = "FalconHeavy" },
            TestContext.CancellationToken
        );

        await response.StatusCode.Should().Because(await response.Content.ReadAsStringAsync(TestContext.CancellationToken)).BeEqualTo(HttpStatusCode.Created);
    }
}
