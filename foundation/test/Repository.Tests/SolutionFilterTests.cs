using System.Text.Json;
using System.Xml.Linq;
using Hosting.Tests.Scaffolding;
using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     Each area has a solution filter, which <c>build/evaluation/write-solution-filters.cs</c> writes from what MSBuild says the projects reference.
/// </summary>
// Both start the same script, which dotnet builds in one place.
[NotInParallel(nameof(SolutionFilterTests))]
public class SolutionFilterTests
{
    // The areas of eng/Paths.props, by which project files name them.
    private static readonly string[] Filters =
    [
        .. XDocument
          .Parse(RepositoryFiles.Read("eng/Paths.props"))
          .Descendants()
          .Select(static z => z.Name.LocalName)
          .Where(static z => z.EndsWith("Source", StringComparison.Ordinal))
          .Select(static z => z[..^"Source".Length].ToLowerInvariant())
          .Select(static z => z == "sample" ? "samples" : z),
    ];

    [Test]
    public async Task Should_Have_A_Filter_For_Each_Area_That_Is_Up_To_Date(CancellationToken cancellationToken)
    {
        await RepositoryFiles.Tracked.Where(z => z.EndsWith(".slnf", StringComparison.Ordinal)).Should().BeEquivalentTo(Filters.Select(z => $"{z}.slnf"));

        // Its message says which filter is wrong and how to write it.
        await Check(RepositoryFiles.Root, cancellationToken);
    }

    [Test]
    public async Task Should_Report_A_Filter_That_Was_Edited(CancellationToken cancellationToken)
    {
        var folder = Directory.CreateTempSubdirectory("solution-filters");
        try
        {
            foreach (var filter in Filters) await File.WriteAllTextAsync(Path.Combine(folder.FullName, $"{filter}.slnf"), RepositoryFiles.Read($"{filter}.slnf"), cancellationToken);
            await File.AppendAllTextAsync(Path.Combine(folder.FullName, "grpc.slnf"), "\n", cancellationToken);
            File.Delete(Path.Combine(folder.FullName, "sdk.slnf"));

            var failure = await Assert.That(() => Check(folder.FullName, cancellationToken)).Throws<InvalidOperationException>();

            await failure!
                 .Message
                 .Split('\n', StringSplitOptions.TrimEntries)
                 .Where(z => z.Contains("mise run filters", StringComparison.Ordinal))
                 .Should()
                 .BeEquivalentTo(
                      [
                          "grpc.slnf is out of date or was edited by hand. Run `mise run filters` and commit what it writes.",
                          "sdk.slnf is out of date or was edited by hand. Run `mise run filters` and commit what it writes.",
                      ]
                  );
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Test]
    public async Task Should_Have_What_The_Sdk_Adds_To_The_Samples()
    {
        var scalar = RepositoryFiles.SolutionProjects.Single(z => z.EndsWith("/Rocket.Surgery.LaunchPad.Scalar.csproj", StringComparison.Ordinal));
        await RepositoryFiles.Tracked.Where(z => z.StartsWith("sample/", StringComparison.Ordinal) && z.EndsWith(".csproj", StringComparison.Ordinal) && RepositoryFiles.Read(z).Contains("LaunchPad.Scalar", StringComparison.Ordinal)).Should().BeEmpty();

        await Projects("samples").Should().Contain(scalar);
    }

    [Test]
    public async Task Should_Leave_The_Tests_Of_Several_Areas_Out_Of_Foundation()
    {
        var projects = Projects("foundation");

        await projects.Where(z => !z.StartsWith("foundation/", StringComparison.Ordinal)).Should().BeEmpty();
        await projects.Should().Contain(z => z.EndsWith("/Validation.Tests.csproj", StringComparison.Ordinal));
        await projects.Where(z => z.EndsWith("/Api.Functional.Tests.csproj", StringComparison.Ordinal)).Should().BeEmpty();
        // what only those tests use
        await projects.Where(z => z.EndsWith("/Api.Functional.GrpcClient.csproj", StringComparison.Ordinal)).Should().BeEmpty();
    }

    private static Task<string> Check(string folder, CancellationToken cancellationToken) =>
        DotnetCli.Run($"run build/evaluation/write-solution-filters.cs -- --check \"{folder}\"", RepositoryFiles.Root, null, cancellationToken);

    private static string[] Projects(string filter)
    {
        using var json = JsonDocument.Parse(RepositoryFiles.Read($"{filter}.slnf"));
        return [.. json.RootElement.GetProperty("solution").GetProperty("projects").EnumerateArray().Select(z => z.GetString()!.Replace('\\', '/'))];
    }
}
