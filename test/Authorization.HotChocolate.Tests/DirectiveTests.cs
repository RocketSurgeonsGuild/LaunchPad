using System.Text.RegularExpressions;

using HotChocolate.Execution;

using Microsoft.Extensions.DependencyInjection;

namespace Authorization.HotChocolate.Tests;

/// <summary>What the schema says of who may use a generated mutation, in Hot Chocolate's own directives.</summary>
public class DirectiveTests
{
    [Test]
    [Arguments("whoAmI", "@authenticated")]
    [Arguments("launchRocket", """@requiresScopes(scopes: [["rockets:write"]])""")]
    [Arguments("openLog", """@requiresScopes( scopes: [["logs:admin", "rockets:read"], ["logs:read", "rockets:read"]] )""")]
    [Arguments("abortLaunch", "@authenticated")]
    [Arguments("scrubLaunch", """@requiresScopes(scopes: [["rockets:write"]])""")]
    [Arguments("announce", "")]
    public async Task Should_Publish_The_Rules_Of_A_Request(string field, string expected)
    {
        await using var app = await Application.Start();
        var executor = await app.Services.GetRequiredService<IRequestExecutorProvider>().GetExecutorAsync(cancellationToken: Application.Cancellation);
        var schema = Regex.Replace(executor.Schema.ToString()!, @"\s+", " ");
        // Hot Chocolate writes the cost of a field after its other directives.
        var published = Regex.Match(schema[schema.IndexOf("type Mutation", StringComparison.Ordinal)..], $@" {field}\(.*?\): \w+!? (.*?)@cost\(").Groups[1].Value;
        await published.Trim().Should().BeEqualTo(expected);
    }
}
