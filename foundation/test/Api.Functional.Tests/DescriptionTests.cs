extern alias keryxserver;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.TestHost;
using Launches = keryxserver::Api.Functional.Keryx.Server;

namespace Api.Functional.Tests;

/// <summary>What the schema of a running GraphQL server says of an operation.</summary>
public class DescriptionTests
{
    // The mutation of RecoverRocket has a description and no summary.
    [Test]
    public async Task Should_Have_A_Description_Without_A_Summary_In_The_GraphQL_Schema(CancellationToken cancellationToken)
    {
        await using var server = await Launches.ServerApp.StartAsync(graphql: true, unions: true);
        using var http = server.GetTestClient();
        var schema = await http.GetStringAsync(new Uri("graphql?sdl", UriKind.Relative), cancellationToken);

        // The description of a field is a string of one line or a block in front of it.
        await Regex.IsMatch(schema, "\"\\s*Takes a landed rocket back into service\\.\\s*\"+\\s*recoverRocket\\(").Should().BeTrue();
    }
}
