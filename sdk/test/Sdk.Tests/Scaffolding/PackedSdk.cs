namespace Sdk.Tests.Scaffolding;

/// <summary>
///     The LaunchPad SDKs (<c>Rocket.Surgery.LaunchPad.Sdk</c> and the others in <c>sdk/src</c>) and the packages they add to an
///     application, packed from the repository into a feed of their own, once for all the tests.
/// </summary>
/// <param name="Feed">The feed.</param>
/// <param name="SdkFiles">The files in the SDK package, without the package bookkeeping or the icon CI adds.</param>
/// <param name="PackagesProps">The text of the props file the SDK generates when it is packed.</param>
/// <param name="ConsoleSdkFiles">The files in the console SDK package (<see cref="ConsoleSdkPackageId" />), as <paramref name="SdkFiles" />.</param>
/// <param name="ConsolePackagesProps">The text of the props file the console SDK generates when it is packed.</param>
/// <param name="Mirrors">
///     The mirrors of the Microsoft SDKs (<c>Rocket.Surgery.LaunchPad.Sdk.Web</c>, ...), by the name after <see cref="SdkPackageId" />
///     (<see cref="MirrorNames" />): the files of each package and the text of its props file, as <paramref name="SdkFiles" />.
/// </param>
internal sealed record PackedSdk(
    PackedFeed Feed,
    IReadOnlyList<string> SdkFiles,
    string PackagesProps,
    IReadOnlyList<string> ConsoleSdkFiles,
    string ConsolePackagesProps,
    IReadOnlyDictionary<string, PackedSdkPackage> Mirrors
)
{
    /// <summary>
    ///     The id of the SDK package.
    /// </summary>
    public const string SdkPackageId = "Rocket.Surgery.LaunchPad.Sdk";

    /// <summary>
    ///     The id of the console SDK package, which chains Joinery.Dovetail.Sdk.Console instead of Joinery.Dovetail.Sdk.
    /// </summary>
    public const string ConsoleSdkPackageId = "Rocket.Surgery.LaunchPad.Sdk.Console";

    /// <summary>
    ///     The mirrors of the Microsoft SDKs, each <c>Rocket.Surgery.LaunchPad.Sdk.{Name}</c> in <c>sdk/src/{Name}</c>, which chains
    ///     <c>Joinery.Dovetail.Sdk.{Name}</c>.
    /// </summary>
    public static readonly IReadOnlyList<string> MirrorNames = ["Web", "Worker", "Razor", "BlazorWebAssembly", "WebAssembly", "WindowsDesktop"];

    /// <summary>
    ///     The id of the package of a mirror.
    /// </summary>
    /// <param name="name">The name of the mirror (<see cref="MirrorNames" />).</param>
    /// <returns>The package id.</returns>
    public static string MirrorPackageId(string name) => $"{SdkPackageId}.{name}";

    /// <summary>
    ///     The version of every package in the feed.
    /// </summary>
    public string Version => Feed.Version;

    /// <summary>
    ///     Packs the packages, or returns the pack of this run.
    /// </summary>
    /// <returns>The packages.</returns>
    public static Task<PackedSdk> Pack() => _packed.Value;

    /// <summary>
    ///     Deletes the feed. Called once when the test session ends.
    /// </summary>
    public static void Clean()
    {
        if (_packed is { IsValueCreated: true, Value: { IsCompletedSuccessfully: true } packed }) packed.Result.Feed.Delete();
    }

    /// <summary>
    ///     Replaces the versions that change from run to run (this run's packages) or with a dependency update (Dovetail's, Chirograph's)
    ///     in a text with a placeholder, so snapshots hold what is stable.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The text with placeholders.</returns>
    /// <remarks>
    ///     The version of each third-party package the SDK adds (<see cref="ThirdPartyPackages" />), in the Packages.props it generates, is the
    ///     one the repository pins, which a dependency update changes too: it becomes <c>{Pinned}</c>.
    /// </remarks>
    public string Scrub(string text)
    {
        foreach (var (packageId, property) in ThirdPartyPackages)
        {
            text = text.Replace($">{Repository.PackageVersion(packageId, "net11.0")}</{property}>", $">{{Pinned}}</{property}>", StringComparison.Ordinal);
        }

        return text.Replace(Version, "{LaunchPadVersion}", StringComparison.Ordinal)
                   .Replace(DovetailVersion, "{DovetailVersion}", StringComparison.Ordinal)
                   .Replace(ChirographVersion, "{ChirographVersion}", StringComparison.Ordinal);
    }

    /// <summary>
    ///     A package the SDK added to an application, as a snapshot holds it: <c>Id Version (SDK)</c>, with the version of a third-party
    ///     package that is the one the repository pins as <c>{Pinned}</c>.
    /// </summary>
    /// <param name="packageId">The package.</param>
    /// <param name="version">The version the SDK gave it.</param>
    /// <returns>The package and its version.</returns>
    public string ScrubPackage(string packageId, string? version) =>
        IsThirdPartyPackage(packageId) && version == Repository.PackageVersion(packageId, "net11.0")
            ? $"{packageId} {{Pinned}} (SDK)"
            : Scrub($"{packageId} {version} (SDK)");

    /// <summary>
    ///     Whether the SDK adds <paramref name="packageId" /> with a version of its own: a third-party package, or
    ///     <c>OpenTelemetry.Extensions.Hosting</c>, which takes the version Dovetail's SDK gives a file-based app.
    /// </summary>
    /// <param name="packageId">The package.</param>
    /// <returns><see langword="true" /> for a third-party package the SDK adds.</returns>
    public static bool IsThirdPartyPackage(string packageId) =>
        packageId == "OpenTelemetry.Extensions.Hosting" || ThirdPartyPackages.Any(z => z.PackageId == packageId);

    /// <summary>
    ///     The third-party packages the SDK adds (sdk/src/LaunchPad/Sdk/Rocket.Surgery.LaunchPad.Detection.OpenTelemetry.targets), each with
    ///     the property of its version in the Packages.props the SDK generates when it is packed (sdk/src/Directory.Build.targets).
    /// </summary>
    public static readonly (string PackageId, string Property)[] ThirdPartyPackages =
    [
        ("OpenTelemetry.Exporter.OpenTelemetryProtocol", "LaunchPadOpenTelemetryExporterVersion"),
        ("OpenTelemetry.Instrumentation.Http", "LaunchPadOpenTelemetryHttpInstrumentationVersion"),
        ("OpenTelemetry.Instrumentation.Runtime", "LaunchPadOpenTelemetryRuntimeInstrumentationVersion"),
        ("OpenTelemetry.Instrumentation.Process", "LaunchPadOpenTelemetryProcessInstrumentationVersion"),
        ("OpenTelemetry.Instrumentation.AspNetCore", "LaunchPadOpenTelemetryAspNetCoreInstrumentationVersion"),
        ("Serilog.Sinks.OpenTelemetry", "LaunchPadSerilogOpenTelemetryVersion"),
    ];

    /// <summary>
    ///     The version of Dovetail the repository pins, which the SDK chains.
    /// </summary>
    public static string DovetailVersion => Repository.PackageVersion("Joinery.Dovetail.Sdk", "net11.0");

    /// <summary>
    ///     The version of Chirograph the repository pins, which every LaunchPad SDK chains.
    /// </summary>
    public static string ChirographVersion => Repository.PackageVersion("Chirograph", "net11.0");

    private static async Task<PackedSdk> PackCore()
    {
        var feed = await PackedFeed.Pack("sdk");
        var (files, packagesProps) = await ReadSdk(feed, SdkPackageId);
        var (consoleFiles, consolePackagesProps) = await ReadSdk(feed, ConsoleSdkPackageId);
        var mirrors = new Dictionary<string, PackedSdkPackage>(StringComparer.Ordinal);
        foreach (var name in MirrorNames) mirrors[name] = await ReadSdk(feed, MirrorPackageId(name));

        return new(feed, files, packagesProps, consoleFiles, consolePackagesProps, mirrors);
    }

    private static async Task<PackedSdkPackage> ReadSdk(PackedFeed feed, string packageId)
    {
        using var package = await feed.Open(packageId);
        using var reader = new StreamReader(package.GetEntry("Sdk/Packages.props")?.Open() ?? throw new InvalidOperationException($"{packageId} has no Sdk/Packages.props"));
        return new(PackedFeed.Files(package), await reader.ReadToEndAsync());
    }

    private static readonly Lazy<Task<PackedSdk>> _packed = new(PackCore);
}

/// <summary>
///     An SDK package of the feed.
/// </summary>
/// <param name="Files">The files in the package, without the package bookkeeping or the icon CI adds.</param>
/// <param name="PackagesProps">The text of the props file the SDK generates when it is packed.</param>
internal sealed record PackedSdkPackage(IReadOnlyList<string> Files, string PackagesProps);
