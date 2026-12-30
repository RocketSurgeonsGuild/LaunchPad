using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis;

using Rocket.Surgery.LaunchPad.Authorization;

namespace Generators.Grpc.Tests;

/// <summary>
///     The directives a generated mutation has for the access rules of its request: a <c>[RequiresScopes]</c> for each set of scopes that is
///     enough, or <c>[Authenticated]</c>. What HotChocolate makes of them is in <c>Authorization.HotChocolate.Tests</c>.
/// </summary>
public class GraphQLDirectiveTests() : GeneratorTest()
{
    [Test]
    [Arguments("", "")]
    [Arguments("[AllowAnonymousRequest]", "")]
    [Arguments("[RequireSignedIn]", "Authenticated")]
    [Arguments("[RequirePolicy(\"crew\")]", "Authenticated")]
    [Arguments("[RequireScope(\"a\", \"b\")]", "a b")]
    [Arguments("[RequireScope(\"a\"), RequireScope(\"b\", \"a\")]", "a b")]
    [Arguments("[RequireAnyScope(\"a\", \"b\")]", "a|b")]
    [Arguments("[RequireAnyScope(\"b\", \"c\"), RequireScope(\"a\")]", "a b|a c")]
    [Arguments("[RequireAnyScope(\"a\", \"b\"), RequireAnyScope(\"c\", \"d\")]", "a c|a d|b c|b d")]
    // Who has a and b has what the shorter one asks, so nobody needs both.
    [Arguments("[RequireAnyScope(\"a\", \"b\"), RequireAnyScope(\"b\", \"c\")]", "a c|b")]
    [Arguments("[RequireAnyScope(\"a\", \"b\"), RequireScope(\"a\")]", "a")]
    // Being signed in, or meeting a policy, adds no scope.
    [Arguments("[RequireSignedIn, RequireScope(\"a\"), RequirePolicy(\"crew\")]", "a")]
    // The scopes a caller needs for certain, and nothing that would keep out one who has the name the generator can't read.
    [Arguments("[RequireScope(\"a\"), RequireAnyScope(\"b\", Missing.Scope)]", "a")]
    [Arguments("[RequireAnyScope(\"a\", Missing.Scope)]", "Authenticated")]
    public async Task Should_Publish_The_Rules_Of_A_Request(string rules, string expected) => await string.Join('|', await Published(rules)).Should().BeEqualTo(expected);

    [Test]
    public async Task Should_Publish_The_Rules_Of_A_Base_Class() => await string.Join('|', await Published("[RequireAnyScope(\"b\", \"c\")]", "[RequireScope(\"a\")]")).Should().BeEqualTo("a b|a c");

    // Three rules of twenty scopes make eight thousand alternatives; the first of them are enough to call the operation.
    [Test]
    public async Task Should_Publish_The_First_Sixteen_Alternatives()
    {
        static string Any(string prefix) => $"RequireAnyScope({string.Join(", ", Enumerable.Range(1, 20).Select(i => $"\"{prefix}{i}\""))})";
        var published = await Published($"[{Any("a")}, {Any("b")}, {Any("c")}]");

        await published.Should().HaveCount(16);
        await published[0].Should().BeEqualTo("a1 b1 c1");
        await published.All(scopes => scopes.Split(' ') is [['a', ..], ['b', ..], ['c', ..]]).Should().BeTrue();
    }

    private async Task<string[]> Published(string rules, string baseRules = "")
    {
        var contracts = await CompileContracts(Mediator.Keryx, Contracts.For(Mediator.Keryx));
        // The request is in the project of its host, where a name another generator writes can't be read yet.
        var result = await GraphQLServer(Mediator.Keryx, contracts)
                          .AddReferences(typeof(RequireScopeAttribute).Assembly)
                          .ExpectCompilerDiagnostics(rules.Contains("Missing.", StringComparison.Ordinal) ? ["CS0103"] : [])
                          .AddSources(
                               $$"""
                               using Keryx;
                               using Rocket.Surgery.LaunchPad.Api;
                               using Rocket.Surgery.LaunchPad.Authorization;

                               namespace Sample.Server;

                               public sealed record Launch(string Rocket);
                               {{baseRules}} public abstract record RocketRequest;
                               public static class LaunchRocket
                               {
                                   {{rules}} public sealed record Request(string Rocket) : RocketRequest, IRequest<Launch>;
                               }

                               [Operation<LaunchRocket.Request>]
                               public partial class RocketsMutations;
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);
        var host = result.FinalCompilation.SyntaxTrees.Single(tree => tree.FilePath.EndsWith("RocketsMutations.GraphQL.g.cs", StringComparison.Ordinal)).ToString();
        return
        [
            .. Regex.Matches(host, @"\[(?:(Authenticated)|RequiresScopes\((.*?)\))\]")
                    .Select(match => match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value.Replace("\"", "", StringComparison.Ordinal).Replace(",", "", StringComparison.Ordinal)),
        ];
    }
}
