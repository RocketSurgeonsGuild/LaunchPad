using System.Text.RegularExpressions;
using System.Xml.Linq;
using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     Which assemblies see the internals of a package is said in its own project file, one by one. A list all packages share hides which of them
///     depend on each other, and a name that no project has any more opens nothing and says nothing.
/// </summary>
public partial class InternalsTests
{
    private static readonly string[] Projects = [.. RepositoryFiles.Tracked.Where(z => z.EndsWith(".csproj", StringComparison.Ordinal))];

    private static readonly HashSet<string> Assemblies = [.. Projects.Select(z => AssemblyName(z, RepositoryFiles.Read(z)))];

    [Test]
    public async Task Should_Open_Internals_To_Assemblies_Of_The_Repository_Only()
    {
        string[] unknown = [.. RepositoryFiles.Tracked.Where(IsBuildFile).SelectMany(z => Unknown(z, RepositoryFiles.Read(z)))];
        await unknown.Should().BeEmpty();
    }

    [Test]
    public async Task Should_Open_The_Internals_Of_A_Package_In_Its_Own_Project_Only()
    {
        string[] shared = [.. RepositoryFiles.Tracked.Where(IsBuildFile).SelectMany(z => Shared(z, RepositoryFiles.Read(z)))];
        await shared.Should().BeEmpty();
    }

    // The two tests above read the projects only.
    [Test]
    public async Task Should_Open_Internals_In_Project_Files_Only()
    {
        string[] attributes = [.. RepositoryFiles.Tracked.Where(static z => z.Contains("/src/", StringComparison.Ordinal) && ( IsBuildFile(z) || z.EndsWith(".cs", StringComparison.Ordinal) )).Where(static z => IsAttribute(RepositoryFiles.Read(z)))];
        await attributes.Should().BeEmpty();
    }

    [Test]
    [Arguments("""[assembly: InternalsVisibleTo("AspNetCore.Tests")]""", true)]
    [Arguments("""[assembly: System.Runtime.CompilerServices.InternalsVisibleToAttribute("AspNetCore.Tests")]""", true)]
    [Arguments("""<AssemblyAttribute Include="System.Runtime.CompilerServices.InternalsVisibleToAttribute" />""", true)]
    [Arguments("""<InternalsVisibleTo Include="AspNetCore.Tests" />""", false)]
    public async Task Should_Report_The_Attribute(string text, bool isReported) => await IsAttribute(text).Should().BeEqualTo(isReported);

    // The tests above would say nothing either if they found no project that opens its internals.
    [Test]
    public async Task Should_Read_The_Projects()
    {
        await Names(RepositoryFiles.Read(Projects.Single(z => z.EndsWith("/Rocket.Surgery.LaunchPad.AspNetCore.csproj", StringComparison.Ordinal)))).Should().Contain("AspNetCore.Tests");
        await Assemblies.Should().Contain("Sample.Graphql.Executable");
    }

    [Test]
    [Arguments("Rocket.Surgery.LaunchPad.AspNetCore", null)]
    [Arguments("Rocket.Surgery.LaunchPad.Commands", "Rocket.Surgery.LaunchPad.Commands")]
    [Arguments("AspNetCore.Tests;Rocket.Surgery.LaunchPad.Pages", "Rocket.Surgery.LaunchPad.Pages")]
    [Arguments("AspNetCore.Tests, PublicKey=0024", null)]
    public async Task Should_Report_An_Assembly_No_Project_Builds(string names, string? unknown)
    {
        string[] expected = unknown is null ? [] : [$"grpc/src/Grpc/Grpc.csproj opens its internals to {unknown}, which no project builds"];
        await Unknown("grpc/src/Grpc/Grpc.csproj", Opening(names)).Should().BeEquivalentTo(expected);
    }

    [Test]
    [Arguments("eng/Source.props", true)]
    [Arguments("Directory.Build.targets", true)]
    [Arguments("sdk/src/Directory.Build.props", true)]
    // The samples are no packages.
    [Arguments("eng/Sample.props", false)]
    [Arguments("grpc/src/Sample.props", true)]
    [Arguments("grpc/src/Grpc/Grpc.csproj", false)]
    public async Task Should_Report_A_Shared_File_That_Opens_Internals(string file, bool isReported)
    {
        string[] expected = isReported ? [$"{file} opens internals to AspNetCore.Tests: say so in the project that has them"] : [];
        await Shared(file, Opening("AspNetCore.Tests")).Should().BeEquivalentTo(expected);
    }

    private static string Opening(string names) => $"""<Project><ItemGroup><InternalsVisibleTo Include="{names}" /></ItemGroup></Project>""";

    private static bool IsBuildFile(string file) => Path.GetExtension(file) is ".csproj" or ".props" or ".targets";

    private static IEnumerable<string> Unknown(string file, string text) =>
        Names(text).Where(static z => !Assemblies.Contains(z)).Select(z => $"{file} opens its internals to {z}, which no project builds");

    private static IEnumerable<string> Shared(string file, string text) =>
        file.EndsWith(".csproj", StringComparison.Ordinal) || file is "eng/Sample.props" or "eng/Sample.targets"
            ? []
            : Names(text).Select(z => $"{file} opens internals to {z}: say so in the project that has them");

    private static bool IsAttribute(string text) => Attribute().IsMatch(text);

    [GeneratedRegex("""InternalsVisibleTo(Attribute)?\s*\(|InternalsVisibleToAttribute""")]
    private static partial Regex Attribute();

    // An assembly's key, if it has one, comes after its name.
    private static IEnumerable<string> Names(string text) =>
        XDocument
           .Parse(text)
           .Descendants()
           .Where(static z => z.Name.LocalName == "InternalsVisibleTo")
           .SelectMany(static z => ( (string?)z.Attribute("Include") ?? "" ).Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
           .Select(static z => z.Split(',')[0]);

    private static string AssemblyName(string file, string text) =>
        XDocument.Parse(text).Descendants().FirstOrDefault(static z => z.Name.LocalName == "AssemblyName")?.Value ?? Path.GetFileNameWithoutExtension(file);
}
