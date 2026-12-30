using System.Text.RegularExpressions;
using System.Xml.Linq;
using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     A project file names what is in another area by the property of that area (<c>eng/Paths.props</c>), never by counting folder levels: such
///     a path breaks when either area moves. As the areas still share <c>src</c> and <c>test</c>, a wrong path works until then, so this test
///     knows which folder belongs to which area.
/// </summary>
public partial class RelativePathTests
{
    // Where the folders of src/ and test/ go; the others are foundation's. Delete it when nothing is left in those two.
    private static readonly Dictionary<string, string[]> Areas = new()
    {
        ["grpc"] = ["Grpc", "Validation.Grpc"],
        ["openapi"] = ["Scalar"],
        ["hotchocolate"] =
        [
            "HotChocolate", "StrawberryShake", "StrawberryShake.Spatial", "Validation.HotChocolate", "NodaTime.HotChocolate", "NodaTime.StrawberryShake",
            "Authorization.HotChocolate", "Graphql", "NodaTime.Graphql",
        ],
        ["eventing"] =
        [
            "Foundation.Events", "Foundation.Events.Receiving", "EntityFramework.Events", "AsyncApi", "SignalR", "ServerSentEvents", "AzureServiceBus",
            "AzureServiceBus.AzureFunctions", "AzureFunctions.Events",
        ],
        ["sdk"] = ["Sdks", "Sdk"],
    };

    // The area each property names, and the folder it is now.
    private static readonly Dictionary<string, (string Area, string Folder)> Properties = XDocument
       .Parse(RepositoryFiles.Read("eng/Paths.props"))
       .Descendants("PropertyGroup")
       .Elements()
       .Where(z => z.Name.LocalName != "LaunchPadRoot")
       .ToDictionary(
            z => z.Name.LocalName,
            z => (z.Name.LocalName switch
            {
                "SampleTests" => "sample/test",
                "SharedTests" => "foundation",
                var name => PropertyName().Match(name).Groups[1].Value.ToLowerInvariant(),
            }, z.Value.Replace("$(LaunchPadRoot)", "", StringComparison.Ordinal))
        );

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
    public async Task Should_Know_Every_Folder_It_Lists()
    {
        string[] folders = [.. RepositoryFiles.SolutionProjects.Select(z => z.Split('/')).SelectMany(z => z.Take(3)).Distinct()];
        await Areas.Values.SelectMany(z => z).Where(z => !folders.Contains(z) && !folders.Contains($"{z}.Tests")).Should().BeEmpty();
    }

    [Test]
    [Arguments("grpc/src/Grpc/Grpc.csproj", "../../../foundation/src/Foundation/Foundation.csproj", true)]
    [Arguments("grpc/src/Grpc/Grpc.csproj", "$(MSBuildThisFileDirectory)../../../Directory.Build.props", true)]
    [Arguments("grpc/test/Grpc.Tests/Grpc.Tests.csproj", @"..\..\src\Grpc\Grpc.csproj", false)]
    [Arguments("test/Grpc.Tests/Grpc.Tests.csproj", @"..\..\src\Validation.Grpc\Validation.Grpc.csproj", false)]
    [Arguments("src/SignalR/SignalR.csproj", @"..\Foundation\Foundation.csproj", true)]
    [Arguments("src/SignalR/SignalR.csproj", @"..\Foundation.Events\Foundation.Events.csproj", false)]
    [Arguments("test/Sdk.Tests/Sdk.Tests.csproj", "../AzureServiceBus.Tests/ServiceBusEmulator.cs", true)]
    [Arguments("test/Api/Aot/Server/Server.csproj", "../../../../src/Grpc/Grpc.csproj", true)]
    [Arguments("test/Api/Aot/Server/Server.csproj", "../../../../src/Foundation/Foundation.csproj", false)]
    [Arguments("sample/Sample.Grpc/Sample.Grpc.csproj", "../../src/Primitives/Primitives.csproj", true)]
    [Arguments("test/Sample.Grpc.Tests/Sample.Grpc.Tests.csproj", "../../sample/Sample.Grpc/Sample.Grpc.csproj", true)]
    public async Task Should_Report_A_Path_That_Leaves_Its_Area(string file, string path, bool leaves)
    {
        string[] expected = leaves ? [$"{file}: {path} leaves {AreaOf(file)}, name it by a property of eng/Paths.props"] : [];
        await Problems(file, Including(path)).Should().BeEquivalentTo(expected);
    }

    [Test]
    [Arguments("$(FoundationSource)Foundation/Foundation.csproj", null)]
    [Arguments("$(SdkSource)LaunchPad/Sdk/Sdk.props", null)]
    [Arguments("$(SampleTests)Sample.Grpc.Tests/A.cs", null)]
    [Arguments("$(SharedTests)OpenApi/*.cs", null)]
    [Arguments("$(FoundationSource)Grpc/Grpc.csproj", "is in grpc, not in the area of FoundationSource")]
    [Arguments("$(EventingSource)AspNetCore/AspNetCore.csproj", "is in foundation, not in the area of EventingSource")]
    [Arguments("$(FoundationSource)../test/Shared/A.cs", "leaves the folder of FoundationSource")]
    [Arguments("$(LaunchPadRoot)src/Grpc/Grpc.csproj", "names the folder of an area, which has a property in eng/Paths.props")]
    public async Task Should_Report_A_Path_That_Names_Another_Area(string path, string? message)
    {
        string[] expected = message is null ? [] : [$"src/SignalR/SignalR.csproj: {path} {message}"];
        await Problems("src/SignalR/SignalR.csproj", Including(path)).Should().BeEquivalentTo(expected);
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
                if (TopFolder().IsMatch(path)) yield return $"{file}: {match.Value} names the folder of an area, which has a property in eng/Paths.props";
            }
            else if (path.Contains("../", StringComparison.Ordinal))
            {
                yield return $"{file}: {match.Value} leaves the folder of {name}";
            }
            else if (Properties.TryGetValue(name, out var property) && path.Length > 0 && AreaOf(property.Folder + path) is var area && area != property.Area)
            {
                yield return $"{file}: {match.Value} is in {area}, not in the area of {name}";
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

    /// <summary>
    ///     The area a file is in, or <see langword="null" /> for one that is in none. The tests of the samples count as one of their own, as they
    ///     aren't beside the samples yet.
    /// </summary>
    private static string? AreaOf(string file) =>
        file.Split('/') switch
        {
            [_] or ["eng" or "build" or "docs", ..] => null,
            ["test", var folder, ..] when folder.StartsWith("Sample.", StringComparison.Ordinal) => "sample/test",
            ["sample", "test", ..] => "sample/test",
            ["src" or "test", var folder, ..] => Areas.FirstOrDefault(z => z.Value.Contains(TestSuffix().Replace(folder, ""))).Key ?? "foundation",
            [var top, ..] => top,
            [] => null,
            _ => throw new NotImplementedException(),
        };

    [GeneratedRegex(@"\.(csproj|props|targets)$")]
    private static partial Regex ProjectFile();

    // AzureServiceBus.Tests.Broker is one of AzureServiceBus' too.
    [GeneratedRegex(@"\.Tests(\..+)?$")]
    private static partial Regex TestSuffix();

    [GeneratedRegex("^(.+?)(Source|Tests)$")]
    private static partial Regex PropertyName();

    [GeneratedRegex("^(src|test|sample)/")]
    private static partial Regex TopFolder();

    [GeneratedRegex(@"\$\((?<name>LaunchPadRoot|[A-Za-z]+(Source|Tests))\)(?<path>[^""';<>)\s]*)")]
    private static partial Regex PropertyPath();

    // Not the folder a search for a file above starts in: GetPathOfFileAbove('Directory.Build.props', '$(MSBuildThisFileDirectory)../')
    [GeneratedRegex(@"(\$\(MSBuild(ThisFile|Project)Directory\)[/\\]?)?(?<path>(\.\.[/\\])+[^"";'<>)]+)")]
    private static partial Regex RelativePath();

    [GeneratedRegex("<!--.*?-->", RegexOptions.Singleline)]
    private static partial Regex XmlComment();
}
