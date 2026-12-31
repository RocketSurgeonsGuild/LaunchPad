using System.Text.RegularExpressions;

namespace Generators.Grpc.Tests;

/// <summary>
///     The description a generated mutation has: the summary and the description of the operation, or the one of them there is. That it is in the
///     schema is in <c>Api.Functional.Tests</c>.
/// </summary>
public class GraphQLDescriptionTests() : GeneratorTest()
{
    [Test]
    [Arguments("", "", null)]
    [Arguments("(Summary = \"Launches it.\")", "", "Launches it.")]
    [Arguments("(Description = \"Once a day.\")", "", "Once a day.")]
    [Arguments("(Summary = \"Launches it.\", Description = \"Once a day.\")", "", "Launches it.\\n\\nOnce a day.")]
    [Arguments("", "/// <summary>Launches it.</summary>", "Launches it.")]
    [Arguments("", "/// <remarks>Once a day.</remarks>", "Once a day.")]
    [Arguments("", "/// <summary>Launches it.</summary><remarks>Once a day.</remarks>", "Launches it.\\n\\nOnce a day.")]
    [Arguments("(Description = \"Twice a day.\")", "/// <remarks>Once a day.</remarks>", "Twice a day.")]
    [Arguments("(Description = \"Once a day.\")", "/// <summary>Launches it.</summary>", "Launches it.\\n\\nOnce a day.")]
    [Arguments("(Summary = \"\", Description = \"Once a day.\")", "", "Once a day.")]
    [Arguments("(Summary = \"Launches it.\", Description = \"\")", "", "Launches it.")]
    public async Task Should_Describe_The_Field(string settings, string documentation, string? expected)
    {
        var contracts = await CompileContracts(Contracts.Source);
        var result = await GraphQLServer(contracts)
                          .AddSources(
                               $$"""
                               using Keryx;
                               using Rocket.Surgery.LaunchPad.Api;

                               namespace Sample.Server;

                               public sealed record Launch(string Rocket);
                               public static class LaunchRocket
                               {
                                   {{documentation}}
                                   public sealed record Request(string Rocket) : IRequest<Launch>;
                               }

                               [Operation<LaunchRocket.Request>{{settings}}]
                               public partial class RocketsMutations;
                               """
                           )
                          .Build()
                          .GenerateAsync(TestContext.CancellationToken);
        var host = result.FinalCompilation.SyntaxTrees.Single(tree => tree.FilePath.Contains("RocketsMutations.GraphQL.", StringComparison.Ordinal)).ToString();
        var description = Regex.Match(host, "GraphQLDescription\\(\"(.*?)\"\\)");

        await ( description.Success ? description.Groups[1].Value : null ).Should().BeEqualTo(expected);
    }
}
