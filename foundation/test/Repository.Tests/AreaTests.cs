using System.Text.RegularExpressions;
using System.Xml.Linq;
using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     Every area builds on foundation, so what foundation ships builds on no other area (ADR-0023). Its tests may reference any of them.
/// </summary>
public partial class AreaTests
{
    [Test]
    public async Task Should_Build_Foundation_On_No_Other_Area()
    {
        string[] files = [.. RepositoryFiles.Tracked.Where(z => z.StartsWith("foundation/src/", StringComparison.Ordinal) && ProjectFile().IsMatch(z))];
        await files.Should().NotBeEmpty();
        await files.SelectMany(z => Problems(z, RepositoryFiles.Read(z))).Should().BeEmpty();

        // What the shared files add to every project, or to every package, is added to foundation's too. What they import is no reference.
        string[] shared = ["Directory.Build.props", "Directory.Build.targets", "eng/Source.props", "eng/Source.targets"];
        await shared.Where(RepositoryFiles.Tracked.Contains).SelectMany(z => Problems(z, RepositoryFiles.Read(z))).Where(z => z.Contains(" references ", StringComparison.Ordinal)).Should().BeEmpty();
    }

    [Test]
    [Arguments("""<ProjectReference Include="../Hosting/Rocket.Surgery.LaunchPad.Hosting.csproj" />""", null)]
    [Arguments("""<Compile Include="../Shared/MediatorLibraries.cs" />""", null)]
    [Arguments(
        """<ProjectReference Include="$(EventingSource)Events.Producers.SignalR/Rocket.Surgery.LaunchPad.Events.Producers.SignalR.csproj" />""",
        "Rocket.Surgery.LaunchPad.Foundation references Rocket.Surgery.LaunchPad.Events.Producers.SignalR, which is in eventing"
    )]
    [Arguments(
        """<ProjectReference Include="..\Hosting\Rocket.Surgery.LaunchPad.Hosting.csproj;..\..\..\grpc\src\Grpc\Rocket.Surgery.LaunchPad.Grpc.csproj" />""",
        "Rocket.Surgery.LaunchPad.Foundation references Rocket.Surgery.LaunchPad.Grpc, which is in grpc"
    )]
    [Arguments(
        """<PackageReference Include="Rocket.Surgery.LaunchPad.Scalar" />""",
        "Rocket.Surgery.LaunchPad.Foundation references Rocket.Surgery.LaunchPad.Scalar, which is in openapi"
    )]
    [Arguments("""<Compile Include="$(EventingSource)SignalR/A.cs" />""", "Rocket.Surgery.LaunchPad.Foundation uses $(EventingSource)SignalR/A.cs")]
    public async Task Should_Name_The_Project_And_What_It_References(string item, string? message)
    {
        string[] expected = message is null ? [] : [message];
        await Problems("foundation/src/Foundation/Rocket.Surgery.LaunchPad.Foundation.csproj", $"<Project><ItemGroup>{item}</ItemGroup></Project>").Should().BeEquivalentTo(expected);
    }

    private static IEnumerable<string> Problems(string file, string text)
    {
        var name = Path.GetFileNameWithoutExtension(file);
        foreach (var attribute in XDocument.Parse(text).Descendants().Attributes().Where(z => z.Name.LocalName is "Include" or "Project"))
        {
            foreach (var path in attribute.Value.Replace('\\', '/').Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                // A package has the name of its project.
                var project = attribute.Parent!.Name.LocalName switch
                {
                    "ProjectReference" => Path.GetFileName(path),
                    "PackageReference" => $"{path}.csproj",
                    _ => null,
                };
                var target = project is null ? null : RepositoryFiles.SolutionProjects.FirstOrDefault(z => Path.GetFileName(z) == project);
                if (target is not null)
                {
                    if (!target.StartsWith("foundation/", StringComparison.Ordinal)) yield return $"{name} references {Path.GetFileNameWithoutExtension(target)}, which is in {target.Split('/')[0]}";
                }
                else if (OtherArea().IsMatch(path))
                {
                    yield return $"{name} uses {path}";
                }
            }
        }
    }

    [GeneratedRegex(@"\.(csproj|props|targets)$")]
    private static partial Regex ProjectFile();

    // The properties of eng/Paths.props, but for foundation's own.
    [GeneratedRegex(@"\$\((?!Foundation|Shared)[A-Za-z]+(Source|Tests)\)")]
    private static partial Regex OtherArea();
}
