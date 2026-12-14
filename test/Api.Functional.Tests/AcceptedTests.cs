extern alias keryxserver;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Launches = keryxserver::Api.Functional.Keryx.Server;

namespace Api.Functional.Tests;

/// <summary>
///     Work that is accepted and finishes later: <c>StartCountdown</c>'s response is marked <c>[Starts&lt;GetCountdown.Request&gt;]</c>, so the
///     HTTP servers answer 202 with the response, a <c>Location</c> for <c>GetCountdown</c>'s operation and its <c>[RetryAfter]</c> member as
///     <c>Retry-After</c>.
/// </summary>
public class AcceptedTests
{
    private static Task<WebApplication> Start(bool controllers) =>
        Launches.ServerApp.StartAsync(controllers, grpc: false, graphql: false, versioned: false, unions: true);

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Answer_Accepted_With_Where_To_Follow_The_Work(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();
        var id = Guid.NewGuid();

        using var started = await http.PostAsync($"api/launches/{id}/countdown", new StringContent("""{"seconds":4.5}""", Encoding.UTF8, "application/json"), cancellationToken);
        await started.StatusCode.Should().BeEqualTo(HttpStatusCode.Accepted);
        await started.Headers.Location?.OriginalString.Should().BeEqualTo($"/api/launches/{id}/countdown");
        // 4.5 seconds is sent rounded up.
        await started.Headers.RetryAfter?.Delta.Should().BeEqualTo(TimeSpan.FromSeconds(5));
        await ( await started.Content.ReadFromJsonAsync<JsonElement>(cancellationToken) ).GetProperty("id").GetGuid().Should().BeEqualTo(id);

        using var status = await http.GetAsync(started.Headers.Location, cancellationToken);
        await status.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await ( await status.Content.ReadFromJsonAsync<JsonElement>(cancellationToken) ).GetProperty("done").GetBoolean().Should().BeTrue();

        // A null [RetryAfter] member sends no header.
        using var unhurried = await http.PostAsync($"api/launches/{id}/countdown", new StringContent("{}", Encoding.UTF8, "application/json"), cancellationToken);
        await unhurried.StatusCode.Should().BeEqualTo(HttpStatusCode.Accepted);
        await unhurried.Headers.RetryAfter.Should().BeNull();
    }

    // The OpenAPI document lists the 202 with its Location and Retry-After headers.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Describe_Accepted_In_OpenApi(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();

        var document = await http.GetFromJsonAsync<JsonElement>("openapi/v1.json", cancellationToken);
        var operation = document.GetProperty("paths").GetProperty("/api/launches/{id}/countdown").GetProperty("post");

        await operation.GetProperty("responses").EnumerateObject().Select(r => r.Name).Should().Contain("202");
        var headers = operation.GetProperty("responses").GetProperty("202").GetProperty("headers");
        await headers.EnumerateObject().Select(h => h.Name).Should().BeEquivalentTo(["Location", "Retry-After"]);
        await headers.GetProperty("Retry-After").GetProperty("schema").GetProperty("type").GetString().Should().BeEqualTo("integer");
    }
}
