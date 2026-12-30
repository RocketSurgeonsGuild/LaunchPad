using System.Xml.Linq;
using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     The pipeline builds, tests, packs and formats the projects of <c>LaunchPad.slnx</c>, so a project that isn't in it gets none of that.
/// </summary>
public class SolutionTests
{
    // It stands for an application outside the repository: it has a solution of its own and builds from packed packages (samples.yml).
    private static readonly string[] Exceptions = ["Sample.Sdk.Console", "Sample.Sdk.Web", "Sample.Sdk.Worker"];

    [Test]
    public async Task Should_List_Every_Tracked_Project()
    {
        var projects = RepositoryFiles.Tracked.Where(z => z.EndsWith(".csproj", StringComparison.Ordinal)).ToArray();

        await projects.Except(RepositoryFiles.SolutionProjects).Select(z => Path.GetFileNameWithoutExtension(z)).Should().BeEquivalentTo(Exceptions);
        await RepositoryFiles.SolutionProjects.Except(projects).Should().BeEmpty();
    }

    [Test]
    public async Task Should_List_Files_That_Exist()
    {
        var files = XDocument.Parse(RepositoryFiles.Read("LaunchPad.slnx")).Descendants("File").Select(z => z.Attribute("Path")!.Value);

        await files.Except(RepositoryFiles.Tracked).Should().BeEmpty();
    }
}
