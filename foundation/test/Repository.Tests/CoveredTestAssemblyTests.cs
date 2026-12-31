using System.Text.RegularExpressions;
using System.Xml.Linq;
using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     Coverage is measured of a few test assemblies, for the templates nothing else runs. Each has <c>CoveredTestAssembly.cs</c>, without which its
///     process crashes on Linux and macOS once its tests are done.
/// </summary>
public class CoveredTestAssemblyTests
{
    private const string Settings = "foundation/test/coverage.runsettings";
    private const string Switch = "<LaunchPadCoverTestAssembly>true</LaunchPadCoverTestAssembly>";

    private static IReadOnlyList<string> TestProjects { get; } = [.. RepositoryFiles.Tracked.Where(path => path.EndsWith("Tests.csproj", StringComparison.Ordinal))];

    [Test]
    public async Task Should_Prepare_Every_Test_Assembly_That_Is_Measured()
    {
        var modules = XDocument.Parse(RepositoryFiles.Read(Settings)).Descendants("ModulePaths").Elements("Include").Elements("ModulePath").Select(path => path.Value).ToArray();
        var measured = TestProjects.Select(path => Path.GetFileNameWithoutExtension(path)).Where(name => modules.Any(module => Regex.IsMatch($"/bin/{name}.dll", module, RegexOptions.IgnoreCase)));
        var prepared = TestProjects.Where(path => RepositoryFiles.Read(path).Contains(Switch, StringComparison.Ordinal)).Select(path => Path.GetFileNameWithoutExtension(path)).ToArray();

        await prepared.Should().NotBeEmpty();
        // The module paths of the settings, and the projects with the switch.
        await measured.Should().BeEquivalentTo(prepared);
    }
}
