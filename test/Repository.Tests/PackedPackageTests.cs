using System.Xml.Linq;
using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     The packages of <c>eng/PackedPackages.props</c>, which the applications that use LaunchPad as published packages restore. One that is
///     missing shows only where an application needs it, as a restore that fails or, worse, takes the published one.
/// </summary>
public class PackedPackageTests
{
    private const string Prefix = "Rocket.Surgery.LaunchPad.";

    private static readonly XElement[] Listed = [.. XDocument.Parse(RepositoryFiles.Read("eng/PackedPackages.props")).Descendants("LaunchPadPackedPackage")];

    private static readonly string[] Packed = [.. Listed.Select(z => (string)z.Attribute("Include")!)];

    // Those sample/Sample.Sdk packs.
    private static readonly string[] PackedForTheSample = [.. Listed.Where(z => z.Attribute("Only") is null).Select(z => (string)z.Attribute("Include")!)];

    [Test]
    public async Task Should_Pack_Every_Package_The_Sdk_Adds_And_What_It_Depends_On()
    {
        await Added().Should().NotBeEmpty();
        await Missing(Packed).Should().BeEmpty();
        // Sample.Sdk uses the SDKs as well, so what they add can't be for the tests only.
        await Missing(PackedForTheSample).Should().BeEmpty();
    }

    [Test]
    [Arguments("Rocket.Surgery.LaunchPad.AsyncApi", "Rocket.Surgery.LaunchPad.AsyncApi isn't packed: Rocket.Surgery.LaunchPad.Detection.Events.targets adds it")]
    [Arguments("Rocket.Surgery.LaunchPad.Validation.Blazor", "Rocket.Surgery.LaunchPad.Validation.Blazor isn't packed: Rocket.Surgery.LaunchPad.Detection.Validation.targets adds it")]
    [Arguments("Rocket.Surgery.LaunchPad.Foundation.Events", "Rocket.Surgery.LaunchPad.Foundation.Events isn't packed: Rocket.Surgery.LaunchPad.AsyncApi depends on it")]
    [Arguments("Rocket.Surgery.LaunchPad.Primitives.Analyzers", "Rocket.Surgery.LaunchPad.Primitives.Analyzers isn't packed: Rocket.Surgery.LaunchPad.Primitives depends on it")]
    public async Task Should_Name_A_Package_That_Is_Not_Packed(string package, string message)
    {
        await Packed.Should().Contain(package);
        await Missing([.. Packed.Except([package])]).Should().Contain(message);
    }

    [Test]
    public async Task Should_List_Each_Package_Once() => await Packed.GroupBy(z => z).Where(z => z.Count() > 1).Select(z => z.Key).Should().BeEmpty();

    private static string[] Missing(IReadOnlyCollection<string> packed) =>
    [
        .. from package in Added()
           where !packed.Contains(package.Name)
           select $"{package.Name} isn't packed: {package.File} adds it",
        .. from package in packed
           from dependency in Dependencies(package)
           where !packed.Contains(dependency)
           select $"{dependency} isn't packed: {package} depends on it",
    ];

    // The folder above that of the SDK, which has the console SDK and the mirrors as well.
    private static readonly string SdkFolder = Path.GetDirectoryName(Path.GetDirectoryName(RepositoryFiles.SolutionProjects.Single(z => Path.GetFileName(z) == $"{Prefix}Sdk.csproj")))!.Replace('\\', '/') + "/";

    // What the props and targets of the SDKs add to an application, whatever the condition.
    private static (string Name, string File)[] Added() =>
    [
        .. RepositoryFiles
          .Tracked
          .Where(z => z.StartsWith(SdkFolder, StringComparison.Ordinal) && Path.GetExtension(z) is ".props" or ".targets")
          .SelectMany(
               file => XDocument
                      .Parse(RepositoryFiles.Read(file))
                      .Descendants()
                      .Where(z => z.Name.LocalName is "DovetailSdkImplicitPackageReference" or "PackageReference")
                      .SelectMany(z => ( (string?)z.Attribute("Include") ?? "" ).Split(';', StringSplitOptions.TrimEntries))
                      .Where(z => z.StartsWith(Prefix, StringComparison.Ordinal))
                      .Select(z => (z, Path.GetFileName(file)))
           )
          .Distinct(),
    ];

    // A project reference is a dependency of the package unless it is private.
    private static IEnumerable<string> Dependencies(string package) =>
        XDocument
           .Parse(RepositoryFiles.Read(RepositoryFiles.SolutionProjects.Single(z => Path.GetFileNameWithoutExtension(z) == package)))
           .Descendants("ProjectReference")
           .Where(z => (string?)z.Attribute("Include") is not null && !string.Equals((string?)z.Attribute("PrivateAssets"), "all", StringComparison.OrdinalIgnoreCase))
           .Select(z => Path.GetFileNameWithoutExtension(( (string)z.Attribute("Include")! ).Replace('\\', '/')));
}
