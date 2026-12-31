extern alias keryxserver;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.TestHost;
using Launches = keryxserver::Api.Functional.Keryx.Server;

namespace Api.Functional.Tests;

/// <summary>What the schema of a running GraphQL server says of an operation.</summary>
public class DescriptionTests
{
    // The mutation of RecoverRocket has a description and no summary. That one from the XML documentation gets there the same way is in
    // GraphQLDescriptionTests of Generators.Grpc.Tests.
    [Test]
    public async Task Should_Have_A_Description_Without_A_Summary_In_The_GraphQL_Schema(CancellationToken cancellationToken)
    {
        await using var server = await Launches.ServerApp.StartAsync(graphql: true, unions: true);
        using var http = server.GetTestClient();
        var schema = await http.GetStringAsync(new Uri("graphql?sdl", UriKind.Relative), cancellationToken);

        // The description of a field is a string of one line or a block in front of it.
        var described = Regex.Match(schema, "\"\\s*([^\"]+?)\\s*\"+\\s*recoverRocket\\(");
        await described.Groups[1].Value.Should().BeEqualTo("Takes a landed rocket back into service.");
    }
}
