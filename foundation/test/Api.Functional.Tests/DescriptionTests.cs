extern alias keryxserver;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.TestHost;
using Launches = keryxserver::Api.Functional.Keryx.Server;

namespace Api.Functional.Tests;

/// <summary>What the schema of a running GraphQL server says of an operation.</summary>
public class DescriptionTests
{
    // The first is from the attribute, the other from the XML documentation of the project that has the request. Neither operation has a summary.
    [Test]
    [Arguments("recoverRocket", "Takes a landed rocket back into service.")]
    [Arguments("pageRockets", "Reads a page of the rockets whose name starts with the prefix.")]
    public async Task Should_Have_A_Description_Without_A_Summary_In_The_GraphQL_Schema(string field, string description, CancellationToken cancellationToken)
    {
        await using var server = await Launches.ServerApp.StartAsync(graphql: true, unions: true);
        using var http = server.GetTestClient();
        var schema = await http.GetStringAsync(new Uri("graphql?sdl", UriKind.Relative), cancellationToken);

        // The description of a field is a string of one line or a block in front of it.
        var described = Regex.Match(schema, $"\"\\s*([^\"]+?)\\s*\"+\\s*{field}\\(");
        await described.Groups[1].Value.Should().BeEqualTo(description);
    }
}
