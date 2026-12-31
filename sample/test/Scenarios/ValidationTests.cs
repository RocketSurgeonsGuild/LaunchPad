using System.Net;
using System.Text.Json;

namespace Sample.Scenarios;

// The operations validate their requests in the mediator: a rejected request answers the UnprocessableEntity case of its result, a 422 that
// lists the failures by property.
public class ValidationTests : WebAppFixtureTest
{
    [Test]
    [Arguments("", "NotEmpty", "SerialNumber must not be empty")]
    [Arguments("short", "MinLength", "SerialNumber must be at least 10 characters long")]
    [Arguments("1234567890123456789012345678901", "MaxLength", "SerialNumber must be at most 30 characters long")]
    public async Task Should_Answer_An_Invalid_Request_With_The_Failures_By_Property(string serialNumber, string code, string message)
    {
        var response = await AlbaHost.Server.CreateClient().PostAsJsonAsync(
            Rockets,
            new { serialNumber, type = "FalconHeavy" },
            TestContext.CancellationToken
        );

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.UnprocessableEntity);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.CancellationToken));
        var failures = document.RootElement.GetProperty("errors").GetProperty("SerialNumber");
        await failures.EnumerateArray()
                      .Select(static failure => (failure.GetProperty("code").GetString(), failure.GetProperty("message").GetString()))
                      .Should().Contain((code, message));
    }

    // The samples' strong IDs read the empty Guid (RejectEmpty = false): the operation's IsAssigned rule rejects it, before the handler looks it up.
    [Test]
    public async Task Should_Reject_The_Empty_Id()
    {
        var response = await AlbaHost.Server.CreateClient().GetAsync(
            new Uri($"{Rockets}/{Guid.Empty}", UriKind.Relative),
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
            new Uri($"{Rockets}/{Guid.Empty}/launch-records", UriKind.Relative),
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
            Rockets,
            new { serialNumber = "1234567890-valid", type = "FalconHeavy" },
            TestContext.CancellationToken
        );

        await response.StatusCode.Should().Because(await response.Content.ReadAsStringAsync(TestContext.CancellationToken)).BeEqualTo(HttpStatusCode.Created);
    }
}
