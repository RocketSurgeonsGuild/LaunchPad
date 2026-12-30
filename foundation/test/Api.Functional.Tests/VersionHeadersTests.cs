extern alias keryxserver;
using System.Net;
using Asp.Versioning;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Launches = keryxserver::Api.Functional.Keryx.Server;

namespace Api.Functional.Tests;

/// <summary>
///     The version headers of the generated HTTP servers (ADR-0017). A route whose version is in the path is mapped by routing alone, so its
///     endpoint sends its API group's <c>api-supported-versions</c> and <c>api-deprecated-versions</c>, and the <c>Sunset</c>, <c>Deprecation</c>
///     and <c>Link</c> headers of its version's policies, itself. <c>ScrubLaunch</c> is <c>[Deprecated]</c>: its own dates win over its version's
///     policies, on a route whose version is in the path and on one whose version is in the query string. Minimal API endpoints and controllers
///     answer with the same headers, error cases included.
/// </summary>
public class VersionHeadersTests
{
    // 1.0 is deprecated from 2025-01-01 and sunset on 2028-01-01 for every API; 2.0 of versioned-rockets is sunset on 2029-01-01.
    private static void Policies(IServiceCollection services) =>
        services.Configure<ApiVersioningOptions>(
            options =>
            {
                options.ReportApiVersions = true;
                options.Policies.Deprecate(new ApiVersion(1, 0)).Effective(Day(2025, 1, 1)).Link("https://example.com/v1/deprecation");
                options.Policies.Sunset(new ApiVersion(1, 0)).Effective(Day(2028, 1, 1)).Link("https://example.com/v1/sunset");
                options.Policies.Sunset("versioned-rockets", new ApiVersion(2, 0)).Effective(Day(2029, 1, 1)).Link("https://example.com/v2/sunset");
            }
        );

    private static DateTimeOffset Day(int year, int month, int day) => new(year, month, day, 0, 0, 0, TimeSpan.Zero);

    // 2025-01-01 and 2026-01-01 at midnight UTC, in Unix time.
    private const string PolicyDeprecation = "@1735689600";
    private const string ScrubDeprecation = "@1767225600";

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Report_The_Versions_Of_The_Group_And_The_Policies_Of_A_Version_In_The_Path(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Launches.ServerApp.StartAsync(controllers, versioned: true, services: Policies);
        using var http = server.GetTestClient();

        using var created = await http.PostAsJsonAsync("api/v1/versioned-rockets/rocket", new { name = "Falcon" }, cancellationToken);

        await created.StatusCode.Should().BeEqualTo(HttpStatusCode.Created);
        await Header(created, "api-supported-versions").Should().BeEqualTo("2.0");
        await Header(created, "api-deprecated-versions").Should().BeEqualTo("1.0");
        await Header(created, "Deprecation").Should().BeEqualTo(PolicyDeprecation);
        await Header(created, "Sunset").Should().BeEqualTo("Sat, 01 Jan 2028 00:00:00 GMT");
        await Links(created).Should().BeEquivalentTo(["<https://example.com/v1/sunset>; rel=\"sunset\"", "<https://example.com/v1/deprecation>; rel=\"deprecation\""]);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Find_A_Policy_By_The_Group_And_Send_It_On_An_Error_Response(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Launches.ServerApp.StartAsync(controllers, versioned: true, services: Policies);
        using var http = server.GetTestClient();

        // No such rocket: the 404 carries the headers too.
        using var missing = await http.GetAsync(new Uri($"api/v2/versioned-rockets/{Guid.NewGuid()}/rocket", UriKind.Relative), cancellationToken);

        await missing.StatusCode.Should().BeEqualTo(HttpStatusCode.NotFound);
        await Header(missing, "api-supported-versions").Should().BeEqualTo("2.0");
        await Header(missing, "api-deprecated-versions").Should().BeEqualTo("1.0");
        await Header(missing, "Sunset").Should().BeEqualTo("Mon, 01 Jan 2029 00:00:00 GMT");
        await Header(missing, "Deprecation").Should().BeNull();
        await Links(missing).Should().BeEquivalentTo(["<https://example.com/v2/sunset>; rel=\"sunset\""]);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Send_The_Dates_Of_A_Deprecated_Request_In_Place_Of_Its_Version_Policies(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Launches.ServerApp.StartAsync(controllers, versioned: true, services: Policies);
        using var http = server.GetTestClient();

        // RocketNotFound, an error case of the union ScrubLaunch answers.
        using var scrubbed = await http.PostAsJsonAsync($"api/v1/versioned-rockets/{Guid.NewGuid()}/scrub", new { }, cancellationToken);

        await scrubbed.StatusCode.Should().BeEqualTo(HttpStatusCode.NotFound);
        await Header(scrubbed, "api-supported-versions").Should().BeEqualTo("2.0");
        await Header(scrubbed, "api-deprecated-versions").Should().BeEqualTo("1.0");
        await ScrubDates(scrubbed);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Send_The_Dates_Of_A_Deprecated_Request_With_The_Version_In_The_Query_String(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Launches.ServerApp.StartAsync(controllers, versioned: true, services: Policies);
        using var http = server.GetTestClient();

        using var scrubbed = await http.PostAsJsonAsync($"api/query-versioned-rockets/{Guid.NewGuid()}/scrub?api-version=1.0", new { }, cancellationToken);

        await scrubbed.StatusCode.Should().BeEqualTo(HttpStatusCode.NotFound);
        // Asp.Versioning reports this route's versions; the operation's own dates replace its version's policies.
        await Header(scrubbed, "api-supported-versions").Should().BeEqualTo("1.0, 2.0");
        await ScrubDates(scrubbed);
    }

    [Test]
    public async Task Should_Send_The_Same_Headers_From_Minimal_Api_Endpoints_And_Controllers(CancellationToken cancellationToken)
    {
        string[] paths = ["api/v1/versioned-rockets/rocket", $"api/v1/versioned-rockets/{Guid.Empty}/scrub", $"api/query-versioned-rockets/{Guid.Empty}/scrub?api-version=1.0"];
        var answers = new List<string>[2];
        foreach (var controllers in new[] { false, true })
        {
            await using var server = await Launches.ServerApp.StartAsync(controllers, versioned: true, services: Policies);
            using var http = server.GetTestClient();
            var seen = answers[controllers ? 1 : 0] = [];
            foreach (var path in paths)
            {
                using var response = await http.PostAsJsonAsync(path, new { name = "Falcon" }, cancellationToken);
                seen.Add($"{path} {(int)response.StatusCode}");
                foreach (var name in VersionHeaderNames) seen.Add($"{name}: {string.Join(" | ", response.Headers.TryGetValues(name, out var values) ? values : [])}");
            }
        }

        await answers[1].Should().BeEquivalentTo(answers[0]);
    }

    private static readonly string[] VersionHeaderNames = ["api-supported-versions", "api-deprecated-versions", "Deprecation", "Sunset", "Link"];

    // ScrubLaunch's [Deprecated]: deprecated from 2026-01-01, sunset on 2027-01-01, its own link, and none of the 1.0 policies' links.
    private static async Task ScrubDates(HttpResponseMessage response)
    {
        await Header(response, "Deprecation").Should().BeEqualTo(ScrubDeprecation);
        await Header(response, "Sunset").Should().BeEqualTo("Fri, 01 Jan 2027 00:00:00 GMT");
        await Links(response).Should().BeEquivalentTo(["<https://example.com/launches/scrub>; rel=\"deprecation\"", "<https://example.com/launches/scrub>; rel=\"sunset\""]);
    }

    private static string? Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? string.Join(", ", values) : null;

    private static string[] Links(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Link", out var values) ? [.. values.SelectMany(v => v.Split(", ", StringSplitOptions.RemoveEmptyEntries))] : [];
}
