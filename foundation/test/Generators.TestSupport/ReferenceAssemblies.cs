using System.Collections.Concurrent;

using Microsoft.CodeAnalysis;

namespace Generators.TestSupport;

/// <summary>
///     What the compilations of the tests reference, with one reference for each file: compilations that use the same references share the symbols
///     Roslyn reads from them, and one of its own to the core library makes a compilation read all of them again.
/// </summary>
public static class ReferenceAssemblies
{
    private static readonly ConcurrentDictionary<string, MetadataReference> _references = new(StringComparer.Ordinal);

    /// <summary>
    ///     The files of everything the test application is made of: the framework, the packages and the projects it references.
    /// </summary>
    public static IReadOnlyList<string> Files { get; } = ( (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")! ).Split(Path.PathSeparator);

    /// <summary>
    ///     References to all of <see cref="Files" />: every library a generator can look for.
    /// </summary>
    public static IReadOnlyList<MetadataReference> All { get; } = [.. Files.Select(Of)];

    /// <summary>
    ///     .NET without ASP.NET Core, as a class library compiles against it.
    /// </summary>
    public static IReadOnlyList<MetadataReference> Net { get; } =
        [.. Files.Where(IsFramework).Where(static path => Path.GetDirectoryName(path) == Path.GetDirectoryName(typeof(object).Assembly.Location)).Select(Of)];

    /// <summary>
    ///     .NET with ASP.NET Core, as a web application compiles against them.
    /// </summary>
    public static IReadOnlyList<MetadataReference> AspNetCore { get; } =
        [.. Files.Where(static path => IsFramework(path) || IsAspNetCore(path)).Where(static path => path.Contains("Microsoft.NETCore.App", StringComparison.Ordinal) || path.Contains("Microsoft.AspNetCore.App", StringComparison.Ordinal)).Select(Of)];

    /// <summary>
    ///     The one reference of the test run to a file.
    /// </summary>
    /// <param name="path">The path of the assembly.</param>
    /// <returns>The reference.</returns>
    public static MetadataReference Of(string path) => _references.GetOrAdd(path, static path => MetadataReference.CreateFromFile(path));

    private static bool IsFramework(string path) =>
        Path.GetFileName(path) is var name && ( name.StartsWith("System.", StringComparison.Ordinal) || name is "netstandard.dll" or "mscorlib.dll" );

    private static bool IsAspNetCore(string path) =>
        Path.GetFileName(path) is var name && ( name.StartsWith("Microsoft.AspNetCore.", StringComparison.Ordinal) || name.StartsWith("Microsoft.Extensions.", StringComparison.Ordinal) );
}
