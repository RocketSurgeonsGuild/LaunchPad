using System.IO.Compression;
using System.Xml.Linq;

namespace Builds.TestSupport;

/// <summary>
///     LaunchPad packages, packed from the repository into a feed of their own. The version is unique to the run, so a copy an earlier run left in a
///     packages folder cannot stand in for them.
/// </summary>
/// <param name="Folder">The folder holding the packages; a folder with .nupkg files is a NuGet feed.</param>
/// <param name="Version">The version of every package in the feed.</param>
public sealed record PackedFeed(string Folder, string Version)
{
    /// <summary>
    ///     Packs packages the way <c>sample/Sample.Sdk/build/pack.proj</c> does.
    /// </summary>
    /// <param name="name">What the feed is for: a word for its version.</param>
    /// <param name="packageIds">The packages, or none for all of <c>eng/PackedPackages.props</c>.</param>
    /// <returns>The feed.</returns>
    /// <remarks>
    ///     All the projects are packed by one build, so each project they share (Foundation, the analyzers) is built once and the projects build in
    ///     parallel. ArtifactsPath keeps the intermediate files out of the projects' obj folders, where a build running at the same time (a
    ///     developer's, or the other target framework of a test project) would collide with it. The package icon is a file the release pipeline puts in
    ///     .temp, which a checkout does not have, and packing fails without it: nothing here looks at the icon.
    /// </remarks>
    public static async Task<PackedFeed> Pack(string name, params IReadOnlyList<string> packageIds)
    {
        var root = ThrowawayFolder.CreateTemporary($"pack-{name}");
        var feed = Directory.CreateDirectory(Path.Combine(root, "feed")).FullName;
        var version = VersionOf(name, Guid.NewGuid());
        var properties = $"Configuration=Release;ArtifactsPath={Path.Combine(root, "artifacts")};PackageOutputPath={feed};Version={version};PackageVersion={version};PackageIcon=";
        var project = new XElement(
            "Project",
            new XAttribute("DefaultTargets", "PackLaunchPadPackages"),
            new XElement("PropertyGroup", new XElement("LaunchPadPackProperties", properties)),
            new XElement("Import", new XAttribute("Project", Path.Combine(Repository.Root, "eng", "Pack.targets")))
        );
        if (packageIds is not [])
        {
            project.Add(
                new XElement(
                    "ItemGroup",
                    new XElement("LaunchPadPackedPackage", new XAttribute("Remove", "@(LaunchPadPackedPackage)")),
                    packageIds.Select(id => new XElement("LaunchPadPackedPackage", new XAttribute("Include", id)))
                )
            );
        }

        var traversal = Path.Combine(root, "pack.proj");
        await File.WriteAllTextAsync(traversal, new XDocument(project).ToString());
        await DotnetCli.Run($"msbuild \"{traversal}\" -nologo -m -nodeReuse:false", Repository.Root);
        return new(feed, version);
    }

    /// <summary>
    ///     The version of the packages of one run.
    /// </summary>
    /// <param name="name">What the feed is for.</param>
    /// <param name="run">The ID of the run.</param>
    /// <returns>The version.</returns>
    /// <remarks>
    ///     The letter is there for an ID that begins with eight digits: a part of a version that is a number can't begin with a zero, and NuGet
    ///     fails the restore of such a version without saying why (MSB4181).
    /// </remarks>
    public static string VersionOf(string name, Guid run) => $"0.0.0-{name}.r{run.ToString("N")[..8]}";

    /// <summary>
    ///     Opens a package.
    /// </summary>
    /// <param name="packageId">The package id.</param>
    /// <returns>The package.</returns>
    public Task<ZipArchive> Open(string packageId) => ZipFile.OpenReadAsync(Path.Combine(Folder, $"{packageId}.{Version}.nupkg"));

    /// <summary>
    ///     The files in a package, without the package bookkeeping or the icon CI adds, in order.
    /// </summary>
    /// <param name="package">The package.</param>
    /// <returns>The paths.</returns>
    public static IReadOnlyList<string> Files(ZipArchive package)
    {
        ArgumentNullException.ThrowIfNull(package);
        string[] left = ["_rels/", "package/", "images/", "[Content_Types].xml"];
        return
        [
            .. package.Entries.Select(entry => entry.FullName).Where(file => !left.Any(z => file.StartsWith(z, StringComparison.Ordinal))).Order(StringComparer.Ordinal),
        ];
    }

    /// <summary>
    ///     Deletes the feed.
    /// </summary>
    public void Delete() => ThrowawayFolder.Delete(Directory.GetParent(Folder)!.FullName);
}
