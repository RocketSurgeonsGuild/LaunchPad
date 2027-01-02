using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Repository.Tests.Names;

/// <summary>
///     The LaunchPad names in the props and targets the packages and the SDKs ship: the assemblies a template asks for, the packages the detection
///     adds and those it looks for.
/// </summary>
internal static partial class BuildNames
{
    /// <summary>
    ///     Collects the names.
    /// </summary>
    /// <param name="files">The files of the repository.</param>
    /// <param name="only">The one file to collect them from, or <see langword="null" /> for all.</param>
    /// <returns>Each place a name is written in.</returns>
    public static IEnumerable<NameLookup> Collect(SourceFiles files, string? only = null)
    {
        var shipped = files.All.Where(z => ( only is null || z.Key == only )
                                        && ( z.Key.EndsWith(".props", StringComparison.Ordinal) || z.Key.EndsWith(".targets", StringComparison.Ordinal) )
                                        && !Path.GetFileName(z.Key).StartsWith("Directory.", StringComparison.Ordinal));
        foreach (var (path, text) in shipped)
        {
            foreach (var element in XDocument.Parse(text, LoadOptions.SetLineInfo).Descendants())
            {
                foreach (var attribute in element.Attributes())
                {
                    foreach (var lookup in Read(path, element, attribute, attribute.Name.LocalName, attribute.Value)) yield return lookup;
                }

                if (element.HasElements) continue;
                foreach (var lookup in Read(path, element, element, "", element.Value)) yield return lookup;
            }
        }
    }

    private static IEnumerable<NameLookup> Read(string path, XElement element, IXmlLineInfo position, string attribute, string value)
    {
        foreach (Match match in Name().Matches(value))
        {
            var name = match.Value;
            // StartsWith('Rocket.Surgery.LaunchPad') is about every package, and a text file that isn't there fails the build that packs it.
            if (name == KnownNames.Prefix || name.EndsWith(".txt", StringComparison.Ordinal)) continue;
            var use = name.EndsWith(".targets", StringComparison.Ordinal) || name.EndsWith(".props", StringComparison.Ordinal)
                ? NameUse.File
                : Use(element.Name.LocalName, attribute, value[..match.Index]);
            if (name.EndsWith(".dll", StringComparison.Ordinal)) (name, use) = (name[..^".dll".Length], NameUse.Assembly);
            var item = attribute is not "Include" and not "" && element.Attribute("Include") is { } include ? $" Include=\"{include.Value}\"" : "";
            yield return new(name, use, path, position.LineNumber, attribute.Length == 0 ? $"<{element.Name.LocalName}>" : $"{attribute} of <{element.Name.LocalName}{item}>");
        }
    }

    private static NameUse Use(string element, string attribute, string before) =>
        (element, attribute) switch
        {
            _ when PackageCondition().IsMatch(before) => NameUse.Package,
            _ when AssemblyCondition().IsMatch(before) => NameUse.Assembly,
            ("DovetailSdkImplicitPackageReference" or "PackageReference" or "LaunchPadPackedPackage", "Include") => NameUse.Package,
            // a template is written where the assemblies in its References are referenced
            (_, "References") or ("_LaunchPadFeatureAssembly", "Include") => NameUse.Assembly,
            (_, "Package") => NameUse.Package,
            ("Using", "Include") => NameUse.Namespace,
            ("RuntimeHostConfigurationOption", "Include") => NameUse.Switch,
            _ => NameUse.Unknown,
        };

    [GeneratedRegex(@"Rocket\.Surgery\.LaunchPad(?:\.\w+)*")]
    private static partial Regex Name();

    // @(PackageReference->AnyHaveMetadataValue('Identity', '...')), '%(Identity)' == '...', Copy('%(PackageReference.Identity)').StartsWith('...')
    [GeneratedRegex(@"(PackageReference->AnyHaveMetadataValue\('Identity', '|'%\((PackageReference\.)?Identity\)' == '|%\(PackageReference\.Identity\)'\)\.StartsWith\(')$")]
    private static partial Regex PackageCondition();

    // @(Analyzer->AnyHaveMetadataValue('Filename', '...')), '%(Filename)' == '...'
    [GeneratedRegex(@"(AnyHaveMetadataValue\('Filename', '|'%\(Filename\)' == ')$")]
    private static partial Regex AssemblyCondition();
}
