using System.Text.RegularExpressions;
using System.Xml.Linq;
using Repository.Tests.Architecture;
using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     Every area builds on foundation, so foundation compiles no file of another area and imports none (ADR-0023). What its packages reference
///     is in <see cref="PackageRules" />, which can't see this.
/// </summary>
public partial class AreaTests
{
    [Test]
    public async Task Should_Use_No_File_Of_Another_Area_In_Foundation()
    {
        string[] files = [.. RepositoryFiles.Tracked.Where(z => z.StartsWith("foundation/src/", StringComparison.Ordinal) && ProjectFile().IsMatch(z))];
        await files.Should().NotBeEmpty();
        await files.SelectMany(z => Problems(z, RepositoryFiles.Read(z))).Should().BeEmpty();
    }

    // A reference that every package keeps for itself isn't in what NuGet writes for the rules of the packages.
    [Test]
    public async Task Should_Add_No_Project_Of_Another_Area_To_Every_Package()
    {
        string[] shared = [.. RepositoryFiles.Tracked.Where(static z => z is "Directory.Build.props" or "Directory.Build.targets" or "eng/Source.props" or "eng/Source.targets")];
        await shared.Should().NotBeEmpty();
        await shared.SelectMany(static z => XDocument.Parse(RepositoryFiles.Read(z)).Descendants("ProjectReference").Attributes("Include").Select(static z => z.Value)).Where(static z => OtherArea().IsMatch(z)).Should().BeEmpty();
    }

    [Test]
    [Arguments("""<Compile Include="../Shared/KeryxMediator.cs" />""", null)]
    [Arguments("""<Compile Include="$(FoundationSource)Shared/KeryxMediator.cs" />""", null)]
    [Arguments("""<Compile Include="$(EventingSource)Events/A.cs" />""", "$(EventingSource)Events/A.cs")]
    [Arguments("""<Compile Include="A.cs;$(EventingSource)Events/A.cs" />""", "$(EventingSource)Events/A.cs")]
    [Arguments("""<Import Project="$(GrpcTests)Shared.props" />""", "$(GrpcTests)Shared.props")]
    public async Task Should_Name_The_Project_And_The_File(string item, string? path)
    {
        string[] expected = path is null ? [] : [$"Rocket.Surgery.LaunchPad.Foundation uses {path}"];
        await Problems("foundation/src/Foundation/Rocket.Surgery.LaunchPad.Foundation.csproj", $"<Project>{item}</Project>").Should().BeEquivalentTo(expected);
    }

    private static IEnumerable<string> Problems(string file, string text) =>
        XDocument.Parse(text)
                 .Descendants()
                 .Attributes()
                 .Where(static z => z.Name.LocalName is "Include" or "Project")
                 .SelectMany(static z => z.Value.Replace('\\', '/').Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                 .Where(static z => OtherArea().IsMatch(z))
                 .Select(z => $"{Path.GetFileNameWithoutExtension(file)} uses {z}");

    [GeneratedRegex(@"\.(csproj|props|targets)$")]
    private static partial Regex ProjectFile();

    // The properties of eng/Paths.props, but for foundation's own.
    [GeneratedRegex(@"\$\((?!Foundation|Shared)[A-Za-z]+(Source|Tests)\)")]
    private static partial Regex OtherArea();
}
