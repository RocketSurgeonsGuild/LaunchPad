using System.Collections.Immutable;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Repository.Tests.Names;

/// <summary>
///     The packages, assemblies, namespaces and types the projects of the solution have, read from their source, so the test needs no build.
/// </summary>
internal sealed partial class KnownNames
{
    /// <summary>What every LaunchPad name starts with.</summary>
    public const string Prefix = "Rocket.Surgery.LaunchPad";

    private static readonly CSharpParseOptions Options = new(LanguageVersion.Preview, preprocessorSymbols: ["NET", "NET7_0_OR_GREATER", "NET11_0_OR_GREATER"]);

    private readonly HashSet<string> _packages = [with(StringComparer.Ordinal)];
    private readonly HashSet<string> _assemblies = [with(StringComparer.Ordinal)];
    private readonly HashSet<string> _files = [with(StringComparer.Ordinal)];
    private readonly HashSet<string> _switches = [with(StringComparer.Ordinal)];
    private readonly HashSet<(string Namespace, string Assembly)> _namespaces = [];
    private readonly HashSet<(string Type, string Assembly)> _types = [];
    private readonly HashSet<string> _members = [with(StringComparer.Ordinal)];

    private KnownNames() { }

    /// <summary>
    ///     Reads the names from the repository's files.
    /// </summary>
    /// <param name="files">The path and text of each file, as <see cref="SourceFiles" /> lists them.</param>
    /// <returns>The names.</returns>
    public static KnownNames Read(SourceFiles files)
    {
        var names = new KnownNames();
        foreach (var project in files.Projects)
        {
            names._assemblies.Add(project.AssemblyName);
            if (project.IsPackage) names._packages.Add(project.AssemblyName);
        }

        foreach (var (path, text) in files.All)
        {
            names._files.Add(Path.GetFileName(path));
            if (files.ProjectOf(path) is not { } project) continue;
            if (path.EndsWith(".cs", StringComparison.Ordinal) || path.EndsWith(".cs.template", StringComparison.Ordinal))
            {
                var root = CSharpSyntaxTree.ParseText(text, Options).GetRoot();
                names.Add(root, project.AssemblyName);
                // The attributes a generator writes into a project are a string of the generator.
                foreach (var literal in root.DescendantTokens().Where(z => z.Value is string value && value.Contains($"namespace {Prefix}", StringComparison.Ordinal)))
                {
                    names.Add(CSharpSyntaxTree.ParseText((string)literal.Value!, Options).GetRoot(), project.AssemblyName);
                }
            }
            else if (path.EndsWith(".targets", StringComparison.Ordinal))
            {
                foreach (var option in XDocument.Parse(text).Descendants("RuntimeHostConfigurationOption")) names._switches.Add(option.Attribute("Include")!.Value);
            }
        }

        return names;
    }

    /// <summary>
    ///     What is wrong with a name.
    /// </summary>
    /// <param name="lookup">The name and its use.</param>
    /// <returns>The end of a sentence that starts with the name, or <see langword="null" /> when a project has it.</returns>
    public string? Missing(NameLookup lookup) =>
        lookup.Use switch
        {
            NameUse.Package => _packages.Contains(lookup.Name) ? null : "no project of the solution makes a package with that ID",
            NameUse.Assembly => _assemblies.Contains(lookup.Name) ? null : "no project of the solution makes an assembly with that name",
            NameUse.Namespace => _namespaces.Any(z => z.Namespace == lookup.Name) ? null : "no project of the solution has that namespace",
            NameUse.Switch => _switches.Contains(lookup.Name) ? null : "no targets file of the solution sets that switch",
            NameUse.File => _files.Contains(lookup.Name) ? null : "no project of the solution has a file with that name",
            NameUse.Type => MissingType(lookup),
            NameUse.ShortType => IsShortName(lookup.Name) || OtherLibraries.Types.Contains(lookup.Name)
                ? null
                : "no project of the solution has a type with that name; one of another library goes in OtherLibraries.cs",
            NameUse.Unknown when !lookup.IsText && Uses(lookup.Name) is { Length: > 1 } uses =>
                $"it is {string.Join(" and ", uses.Select(z => $"{z}".ToLowerInvariant()))}, and nothing says which is meant: keep it in a constant whose name ends with one of these words",
            NameUse.Unknown => ( lookup.IsText ? IsKnown(lookup.Name) : IsExactly(lookup.Name) ) ? null : "no project of the solution has a package, an assembly, a namespace or a type with that name",
            _ => throw new ArgumentOutOfRangeException(nameof(lookup), lookup.Use, "not a use of a name"),
        };

    /// <summary>
    ///     Everything a name is, for one whose use can't be read.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>Its uses.</returns>
    public ImmutableArray<NameUse> Uses(string name) =>
    [
        .. new[] { NameUse.Package, NameUse.Assembly, NameUse.Namespace, NameUse.Type }.Where(use => Missing(new(name, use, "", 0, "")) is null),
    ];

    private string? MissingType(NameLookup lookup)
    {
        var assemblies = _types.Where(z => IsNamed(z.Type, lookup)).Select(z => z.Assembly).ToArray();
        return assemblies.Length == 0
            ? lookup is { In: { } ns, InUse: NameUse.Namespace } ? $"no project of the solution has that type in the namespace {ns}" : "no project of the solution has that type"
            : lookup is not { In: { } container, InUse: NameUse.Package or NameUse.Assembly } || assemblies.Contains(container)
            ? null
            : $"it is in {string.Join(" and ", assemblies.Distinct())}, not in {container}";
    }

    // A type that is named without its namespace, or without how many type parameters it has.
    private static bool IsNamed(string type, NameLookup lookup)
    {
        if (type == lookup.Name) return true;
        if (lookup.In is null) return false;
        var name = lookup.Name.Contains('`', StringComparison.Ordinal) ? type : type.Split('`')[0];
        return lookup.InUse == NameUse.Namespace ? name == $"{lookup.In}.{lookup.Name}" : name == lookup.Name || name.EndsWith($".{lookup.Name}", StringComparison.Ordinal);
    }

    /// <summary>
    ///     Whether a type of the solution has the name, in any namespace.
    /// </summary>
    /// <param name="name">The name, with how many type parameters the type has where the code says it: <c>IOptionalTracking`1</c>.</param>
    /// <returns><see langword="true" /> when there is one.</returns>
    public bool IsShortName(string name) => _types.Any(z => z.Type.Split('.', '+')[^1] is var type && ( type == name || type.Split('`')[0] == name ));

    // A name that is looked up is the metadata name: with how many type parameters a type has, and with the suffix of an attribute.
    private bool IsExactly(string name) =>
        _packages.Contains(name)
     || _assemblies.Contains(name)
     || _switches.Contains(name)
     || _namespaces.Any(z => z.Namespace == name)
     || _types.Any(z => z.Type == name)
     || _members.Contains(name);

    // Generated code names a type without how many type parameters it has, an attribute without its suffix, and members.
    private bool IsKnown(string name) =>
        _packages.Contains(name)
     || _assemblies.Contains(name)
     || _switches.Contains(name)
     || _namespaces.Any(z => z.Namespace == name)
     || _types.Any(z => z.Type.Split('`')[0] is var type && ( type == name.Split('`')[0] || type == $"{name}Attribute" ))
     || _members.Contains(name)
     || _members.Any(z => name.StartsWith($"{z}.", StringComparison.Ordinal));

    private void Add(SyntaxNode root, string assembly)
    {
        foreach (var node in root.DescendantNodes())
        {
            switch (node)
            {
                case BaseNamespaceDeclarationSyntax declaration:
                    // Rocket.Surgery.LaunchPad.Foundation is in Rocket.Surgery.LaunchPad, which is no namespace anybody looks up.
                    _namespaces.Add((FullName(declaration), assembly));
                    break;
                case BaseTypeDeclarationSyntax or DelegateDeclarationSyntax:
                    var type = FullName(node);
                    _types.Add((type, assembly));
                    foreach (var member in node.ChildNodes().OfType<MemberDeclarationSyntax>().SelectMany(Members)) _members.Add($"{type.Split('`')[0]}.{member}");
                    break;
                default:
                    break;
            }
        }
    }

    private static IEnumerable<string> Members(MemberDeclarationSyntax member) =>
        member switch
        {
            MethodDeclarationSyntax method => [method.Identifier.ValueText],
            PropertyDeclarationSyntax property => [property.Identifier.ValueText],
            FieldDeclarationSyntax field => field.Declaration.Variables.Select(z => z.Identifier.ValueText),
            EnumMemberDeclarationSyntax value => [value.Identifier.ValueText],
            // the members of an extension block are those of the static class around it
            ExtensionBlockDeclarationSyntax extension => extension.Members.SelectMany(Members),
            _ => [],
        };

    private static string FullName(SyntaxNode node)
    {
        var parent = node.Ancestors().FirstOrDefault(z => z is BaseNamespaceDeclarationSyntax or BaseTypeDeclarationSyntax);
        var name = node switch
        {
            BaseNamespaceDeclarationSyntax declaration => Whitespace().Replace(declaration.Name.ToString(), ""),
            TypeDeclarationSyntax { TypeParameterList: { } parameters } type => $"{type.Identifier.ValueText}`{parameters.Parameters.Count}",
            DelegateDeclarationSyntax { TypeParameterList: { } parameters } type => $"{type.Identifier.ValueText}`{parameters.Parameters.Count}",
            BaseTypeDeclarationSyntax type => type.Identifier.ValueText,
            DelegateDeclarationSyntax type => type.Identifier.ValueText,
            _ => throw new ArgumentException($"{node.Kind()} has no name", nameof(node)),
        };
        return parent is null ? name : $"{FullName(parent)}{( parent is BaseTypeDeclarationSyntax ? '+' : '.' )}{name}";
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
