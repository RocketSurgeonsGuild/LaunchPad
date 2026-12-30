extern alias keryxserver;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Launches = keryxserver::Api.Functional.Keryx.Server;

namespace Api.Functional.Tests;

/// <summary>
///     <c>ScrubLaunch.Request</c> is <c>[Obsolete("Use LaunchRocket instead.")]</c>: every transport that exposes its operation says it is
///     deprecated, with the message as the reason.
/// </summary>
public class DeprecationTests
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Deprecate_The_Operation_In_The_OpenApi_Document(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Launches.ServerApp.StartAsync(controllers, versioned: false, unions: true);
        using var http = server.GetTestClient();
        var document = await http.GetFromJsonAsync<JsonElement>("openapi/v1.json", cancellationToken);
        var paths = document.GetProperty("paths");
        var operation = paths.GetProperty("/api/launches/{id}/scrub").GetProperty("post");

        await operation.GetProperty("deprecated").GetBoolean().Should().BeTrue();
        await operation.GetProperty("description").GetString().Should().BeEqualTo("Deprecated: Use LaunchRocket instead.");
        // The operations whose request isn't obsolete aren't deprecated.
        await paths.GetProperty("/api/launches/{id}").GetProperty("post").TryGetProperty("deprecated", out _).Should().BeFalse();
    }

    [Test]
    public async Task Should_Deprecate_The_Field_In_The_GraphQL_Schema(CancellationToken cancellationToken)
    {
        await using var server = await Launches.ServerApp.StartAsync(graphql: true, unions: true);
        using var http = server.GetTestClient();
        var schema = await http.GetStringAsync(new Uri("graphql?sdl", UriKind.Relative), cancellationToken);

        // A field's directives may wrap onto lines of their own: a field is the text up to the next field.
        var fields = System.Text.RegularExpressions.Regex.Split(schema, @"\n  (?=\w)");
        await fields.Single(f => f.StartsWith("scrubLaunch(", StringComparison.Ordinal)).Should().Contain("@deprecated(reason: \"Use LaunchRocket instead.\")");
        await fields.Single(f => f.StartsWith("launchRocket(", StringComparison.Ordinal)).Should().NotContain("@deprecated");
    }

    [Test]
    public async Task Should_Deprecate_The_Rpc_In_The_Proto()
    {
        var proto = Launches.LaunchesService.GetProto().Split('\n');

        await proto.Single(line => line.TrimStart().StartsWith("rpc ScrubLaunch ", StringComparison.Ordinal)).Should().EndWith("{ option deprecated = true; }");
        await proto.Single(line => line.TrimStart().StartsWith("rpc LaunchRocket ", StringComparison.Ordinal)).Should().EndWith(");");
    }
}
