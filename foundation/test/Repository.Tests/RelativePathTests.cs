using System.Text.RegularExpressions;
using System.Xml.Linq;
using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     A project file names what is in another area by the property of that area (<c>eng/Paths.props</c>), never by counting folder levels: such
///     a path breaks when either area moves.
/// </summary>
public partial class RelativePathTests
{
    // The folders the properties of the areas name, such as grpc/src/.
    private static readonly string[] Folders =
    [
        .. XDocument
          .Parse(RepositoryFiles.Read("eng/Paths.props"))
          .Descendants("PropertyGroup")
          .Elements()
          .Where(z => z.Name.LocalName != "LaunchPadRoot")
          .Select(z => z.Value.Replace("$(LaunchPadRoot)", "", StringComparison.Ordinal)),
    ];

    [Test]
    public async Task Should_Leave_An_Area_Only_By_Its_Property()
    {
        string[] problems =
        [
            .. RepositoryFiles
              .Tracked
              .Where(z => ProjectFile().IsMatch(z) && !z.StartsWith("eng/", StringComparison.Ordinal) && !z.StartsWith("sample/Sample.Sdk/", StringComparison.Ordinal))
              .SelectMany(z => Problems(z, RepositoryFiles.Read(z))),
        ];
        await problems.Should().BeEmpty();
    }

    [Test]
    [Arguments("grpc/src/Grpc/Grpc.csproj", "../../../foundation/src/Foundation/Foundation.csproj", true)]
    [Arguments("grpc/src/Grpc/Grpc.csproj", "$(MSBuildThisFileDirectory)../../../Directory.Build.props", true)]
    [Arguments("grpc/test/Grpc.Tests/Grpc.Tests.csproj", @"..\..\src\Grpc\Grpc.csproj", false)]
    [Arguments("eventing/src/SignalR/SignalR.csproj", @"..\Foundation.Events\Foundation.Events.csproj", false)]
    [Arguments("foundation/test/Api/Aot/Server/Server.csproj", "../../../../../grpc/src/Grpc/Grpc.csproj", true)]
    [Arguments("foundation/test/Api/Aot/Server/Server.csproj", "../../../../src/Foundation/Foundation.csproj", false)]
    [Arguments("sample/Sample.Grpc/Sample.Grpc.csproj", "../../foundation/src/Primitives/Primitives.csproj", true)]
    [Arguments("sample/test/Sample.Grpc.Tests/Sample.Grpc.Tests.csproj", "../../Sample.Grpc/Sample.Grpc.csproj", false)]
    public async Task Should_Report_A_Path_That_Leaves_Its_Area(string file, string path, bool leaves)
    {
        string[] expected = leaves ? [$"{file}: {path} leaves {AreaOf(file)}, name it by a property of eng/Paths.props"] : [];
        await Problems(file, Including(path)).Should().BeEquivalentTo(expected);
    }

    [Test]
    [Arguments("$(FoundationSource)Foundation/Foundation.csproj", null)]
    [Arguments("$(SharedTests)OpenApi/*.cs", null)]
    [Arguments("$(LaunchPadRoot)eng/Pack.targets", null)]
    [Arguments("$(FoundationSource)../test/Shared/A.cs", "leaves the folder of FoundationSource")]
    [Arguments("$(LaunchPadRoot)grpc/src/Grpc/Grpc.csproj", "names the folder of an area, which has a property in eng/Paths.props")]
    public async Task Should_Report_A_Property_That_Is_Not_Of_The_Area(string path, string? message)
    {
        string[] expected = message is null ? [] : [$"eventing/src/SignalR/SignalR.csproj: {path} {message}"];
        await Problems("eventing/src/SignalR/SignalR.csproj", Including(path)).Should().BeEquivalentTo(expected);
    }

    private static string Including(string path) => $"""<Project><ItemGroup><Compile Include="A.cs;{path}" /></ItemGroup></Project>""";

    private static IEnumerable<string> Problems(string file, string text)
    {
        text = XmlComment().Replace(text, "");
        foreach (Match match in PropertyPath().Matches(text))
        {
            var (name, path) = (match.Groups["name"].Value, match.Groups["path"].Value.Replace('\\', '/'));
            if (name == "LaunchPadRoot")
            {
                if (Folders.Any(z => path.StartsWith(z, StringComparison.Ordinal))) yield return $"{file}: {match.Value} names the folder of an area, which has a property in eng/Paths.props";
            }
            else if (path.Contains("../", StringComparison.Ordinal))
            {
                yield return $"{file}: {match.Value} leaves the folder of {name}";
            }
        }

        // A file at the root is in no area, and has no level to count.
        if (AreaOf(file) is not { } own) yield break;
        var folder = Path.GetDirectoryName(file)!;
        foreach (Match match in RelativePath().Matches(PropertyPath().Replace(text, "")))
        {
            // The root is a folder with a name here, so that a path above it is one that leaves it.
            var target = Path.GetFullPath(match.Groups["path"].Value.Replace('\\', '/'), $"/root/{folder}");
            if (!target.StartsWith("/root/", StringComparison.Ordinal) || AreaOf(target["/root/".Length..]) != own)
            {
                yield return $"{file}: {match.Value} leaves {own}, name it by a property of eng/Paths.props";
            }
        }
    }

    /// <summary>The area a file is in, or <see langword="null" /> for one that is in none.</summary>
    private static string? AreaOf(string file) => file.Split('/') is [var top, _, ..] and not ["eng" or "build" or "docs", ..] ? top : null;

    [GeneratedRegex(@"\.(csproj|props|targets)$")]
    private static partial Regex ProjectFile();

    [GeneratedRegex(@"\$\((?<name>LaunchPadRoot|[A-Za-z]+(Source|Tests))\)(?<path>[^""';<>)\s]*)")]
    private static partial Regex PropertyPath();

    // Not the folder a search for a file above starts in: GetPathOfFileAbove('Directory.Build.props', '$(MSBuildThisFileDirectory)../')
    [GeneratedRegex(@"(\$\(MSBuild(ThisFile|Project)Directory\)[/\\]?)?(?<path>(\.\.[/\\])+[^"";'<>)]+)")]
    private static partial Regex RelativePath();

    [GeneratedRegex("<!--.*?-->", RegexOptions.Singleline)]
    private static partial Regex XmlComment();
}
