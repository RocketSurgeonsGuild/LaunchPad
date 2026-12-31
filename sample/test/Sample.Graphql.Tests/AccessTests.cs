using System.Text.Json;

using HotChocolate.Execution;
using HotChocolate.Types;

using Sample.Core;
using Sample.Graphql.Tests.Helpers;
using Sample.Testing;

namespace Sample.Graphql.Tests;

/// <summary>No field of a query or mutation answers a caller who may not ask for it, except those listed here.</summary>
public class AccessTests : GraphQlWebAppFixtureTest
{
    [Test]
    public Task Should_Answer_Nobody_Who_Is_Not_Signed_In() => Check(AlbaHost.Server.CreateClient(), "UNAUTHENTICATED", "AUTH_NOT_AUTHENTICATED");

    [Test]
    public Task Should_Answer_Nobody_Without_Scopes() => Check(AlbaHost.CreateClient([]), "FORBIDDEN", "AUTH_NOT_AUTHORIZED");

    /// <summary>A rocket has its launches, so one scope isn't enough to read either.</summary>
    [Test]
    [Arguments(Scopes.ReadRockets)]
    [Arguments(Scopes.ReadLaunchRecords)]
    public async Task Should_Answer_No_Query_With_One_Of_The_Two_Scopes(string scope)
    {
        foreach (var field in (string[])["rockets", "launchRecords"])
        {
            using var response = await AlbaHost.CreateClient([scope])
                                               .PostAsync("/graphql", JsonContent.Create(new Dictionary<string, string> { ["query"] = $"{{ {field} {{ __typename }} }}" }), TestContext.CancellationToken);

            await ( await response.Content.ReadAsStringAsync(TestContext.CancellationToken) ).Should().Contain("AUTH_NOT_AUTHORIZED");
        }
    }

    private async Task Check(HttpClient client, params string[] refusals)
    {
        var schema = ( await AlbaHost.Services.GetRequestExecutorAsync(cancellationToken: TestContext.CancellationToken) ).Schema;
        var answered = new List<string>();
        foreach (var (operation, type) in new[] { ("query", schema.QueryType), ("mutation", schema.MutationType!) })
        {
            foreach (var field in type.Fields.Where(static z => !z.IsIntrospectionField))
            {
                var arguments = string.Join(", ", field.Arguments.Where(static z => z.Type.IsNonNullType()).Select(static z => $"{z.Name}: {Value(z.Type)}"));
                var selection = field.Type.NamedType().IsCompositeType() ? " { __typename }" : "";
                var query = $"{operation} {{ {field.Name}{( arguments.Length > 0 ? $"({arguments})" : "" )}{selection} }}";
                using var response = await client.PostAsync("/graphql", JsonContent.Create(new Dictionary<string, string> { ["query"] = query }), TestContext.CancellationToken);
                using var result = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(TestContext.CancellationToken), cancellationToken: TestContext.CancellationToken);
                if (!result.RootElement.TryGetProperty("errors", out var errors)) answered.Add(field.Name);
                else await refusals.Should().Contain(errors[0].GetProperty("extensions").GetProperty("code").GetString()!).Because($"{query} answered {errors}");
            }
        }

        // these answer what they were asked with
        await string.Join(", ", answered.Order(StringComparer.Ordinal)).Should().BeEqualTo("geometryTest, nodaTimeTest");
    }

    /// <summary>A value of an input type with no more than it has to have.</summary>
    private static string Value(IType type) =>
        type.NamedType() switch
        {
            InputObjectType input => $"{{ {string.Join(", ", input.Fields.Where(static z => z.Type.IsNonNullType()).Select(static z => $"{z.Name}: {Value(z.Type)}"))} }}",
            EnumType values => values.Values[0].Name,
            { Name: "Int" or "Long" or "Float" or "Decimal" } => "1",
            { Name: "Boolean" } => "true",
            { Name: "String" } => "\"text\"",
            { Name: var name } when name.Contains("Date", StringComparison.Ordinal) || name.Contains("Instant", StringComparison.Ordinal) => "\"2031-04-12T09:30:00Z\"",
            _ => "\"0198a000-0000-7000-8000-000000000001\"",
        };
}
