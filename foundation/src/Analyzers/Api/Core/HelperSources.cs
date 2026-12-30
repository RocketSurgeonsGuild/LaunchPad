using System.Text;

namespace Rocket.Surgery.LaunchPad.Analyzers.Api.Core;

/// <summary>
///     The helpers the generators write into a server that are C# files of their own (<c>Api/Sources</c>), embedded in this assembly as they are.
///     <c>Generators.Helpers.Tests</c> compiles the same files, so what its tests prove holds for every generated server.
/// </summary>
internal static class HelperSources
{
    private const string Prefix = "Rocket.Surgery.LaunchPad.Api.Sources.";
    private const string ClassStart = "    internal static partial class ApiFormat\n    {\n";
    private const string ClassEnd = "\n    }\n}";

    /// <summary>The members of the class in the source <paramref name="name" />, to write into a class of the generated code.</summary>
    public static string Members(string name)
    {
        var source = Read(name);
        var start = source.IndexOf(ClassStart, StringComparison.Ordinal);
        var end = source.LastIndexOf(ClassEnd, StringComparison.Ordinal);
        return start < 0 || end < start
            ? throw new InvalidOperationException($"The source {name} of the generators has no class ApiFormat.")
            : source.Substring(start + ClassStart.Length, end - start - ClassStart.Length);
    }

    private static string Read(string name)
    {
        using var stream = typeof(HelperSources).Assembly.GetManifestResourceStream(Prefix + name + ".cs")
                        ?? throw new InvalidOperationException($"The source {name} is not embedded in the generators.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd().Replace("\r\n", "\n");
    }
}
