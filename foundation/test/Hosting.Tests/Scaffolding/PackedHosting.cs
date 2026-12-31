using System.Xml.Linq;

namespace Hosting.Tests.Scaffolding;

/// <summary>
///     <c>Rocket.Surgery.LaunchPad.Hosting</c>, packed from the repository into a feed of its own, once for all the tests.
/// </summary>
/// <param name="Feed">The feed.</param>
/// <param name="PackageId">The package id.</param>
/// <param name="Version">The package version.</param>
/// <param name="Files">The files in the package (<see cref="PackedFeed.Files" />).</param>
/// <param name="Dependencies">The ids of the packages it depends on, by target framework.</param>
internal sealed record PackedHosting(
    PackedFeed Feed,
    string PackageId,
    string Version,
    IReadOnlyList<string> Files,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Dependencies
)
{
    /// <summary>
    ///     Packs the package, or returns the pack of this run.
    /// </summary>
    /// <returns>The package.</returns>
    public static Task<PackedHosting> Pack() => _packed.Value;

    /// <summary>
    ///     Deletes the feed. Called once when the test session ends.
    /// </summary>
    public static void Clean()
    {
        if (_packed is { IsValueCreated: true, Value: { IsCompletedSuccessfully: true } packed }) packed.Result.Feed.Delete();
    }

    private static async Task<PackedHosting> PackCore()
    {
        const string packageId = "Rocket.Surgery.LaunchPad.Hosting";
        var feed = await PackedFeed.Pack("hosting", packageId);
        using var package = await feed.Open(packageId);
        using var reader = package.Entries.Single(z => z.FullName.EndsWith(".nuspec", StringComparison.Ordinal)).Open();
        var document = XDocument.Load(reader);
        var ns = document.Root!.Name.Namespace;
        var metadata = document.Root.Element(ns + "metadata")!;

        var dependencies = metadata
                          .Element(ns + "dependencies")
                         ?.Elements(ns + "group")
                          .ToDictionary(
                               z => (string?)z.Attribute("targetFramework") ?? "any",
                               z => (IReadOnlyList<string>)[.. z.Elements(ns + "dependency").Select(d => (string)d.Attribute("id")!).Order(StringComparer.Ordinal)]
                           )
                   ?? [];
        return new(feed, (string)metadata.Element(ns + "id")!, (string)metadata.Element(ns + "version")!, PackedFeed.Files(package), dependencies);
    }

    private static readonly Lazy<Task<PackedHosting>> _packed = new(PackCore);
}
