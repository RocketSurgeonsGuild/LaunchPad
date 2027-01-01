using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Rocket.Surgery.LaunchPad.Generation;

/// <summary>
///     Whether a symbol can have an attribute, by what its declarations say. <see cref="ISymbol.GetAttributes" /> binds every attribute of the
///     symbol with its arguments, again after each edit, and is most of the time of a generator that asks it of every type of a project. A
///     generator that looks for one attribute asks this first, which binds nothing.
/// </summary>
internal static class WrittenAttributes
{
    private const string Suffix = "Attribute";
    private const int MostAliases = 4;

    // By tree, which an edit elsewhere leaves as it is.
    private static readonly ConditionalWeakTable<SyntaxTree, Alias[]> InTree = new();
    private static readonly ConditionalWeakTable<Compilation, Alias[]> Global = new();

    /// <summary>Whether the symbol may have an attribute of this name. False is certain, and true says nothing.</summary>
    /// <param name="symbol">A type, a member or a parameter.</param>
    /// <param name="name">The name of the attribute's class, without its namespace, type parameters and <c>Attribute</c>.</param>
    public static bool MayHave(this ISymbol symbol, string name) => symbol.MayHave(name, static (written, name) => written == name);

    /// <summary>The same for one of two names.</summary>
    public static bool MayHave(this ISymbol symbol, string name, string other) => symbol.MayHave((name, other), static (written, names) => written == names.name || written == names.other);

    /// <summary>The same for each name that <paramref name="isName" /> accepts.</summary>
    public static bool MayHave(this ISymbol symbol, Func<string, bool> isName) => symbol.MayHave(isName, static (written, isName) => isName(written));

    private static bool MayHave<T>(this ISymbol symbol, T wanted, Func<string, T, bool> isWanted)
    {
        // What another assembly has is read from its metadata, and what has no declaration can have attributes the compiler writes.
        if (symbol.DeclaringSyntaxReferences is not { IsEmpty: false } references || symbol.ContainingAssembly is not ISourceAssemblySymbol { Compilation: var compilation }) return true;
        // Each part of a partial member has its own declaration and the attributes of both.
        if (symbol is IPropertySymbol { PartialDefinitionPart: { } } or IPropertySymbol { PartialImplementationPart: { } } or IMethodSymbol { PartialDefinitionPart: { } } or IMethodSymbol { PartialImplementationPart: { } }) return true;
        foreach (var reference in references)
        {
            if (ListsOf(reference.GetSyntax()) is not { } lists) return true;
            foreach (var list in lists)
            {
                foreach (var attribute in list.Attributes)
                {
                    var written = NameOf(attribute.Name);
                    if (Is(written) || AliasesOf(written, reference.SyntaxTree, compilation).Any(Is))
                    {
                        return true;
                    }
                }
            }
        }

        return false;

        bool Is(string written) => isWanted(written, wanted) || written.EndsWith(Suffix, StringComparison.Ordinal) && isWanted(written[..^Suffix.Length], wanted);
    }

    private static SyntaxList<AttributeListSyntax>? ListsOf(SyntaxNode declaration) =>
        declaration switch
        {
            MemberDeclarationSyntax member => member.AttributeLists,
            BaseParameterSyntax parameter => parameter.AttributeLists,
            VariableDeclaratorSyntax { Parent.Parent: BaseFieldDeclarationSyntax field } => field.AttributeLists,
            _ => null,
        };

    private static string NameOf(NameSyntax name) =>
        name switch
        {
            SimpleNameSyntax simple => simple.Identifier.ValueText,
            QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
            AliasQualifiedNameSyntax qualified => qualified.Name.Identifier.ValueText,
            _ => "",
        };

    // What an alias of this name stands for, by the name it was given: [NotNull] is one in many projects, where two libraries have that attribute.
    private static IEnumerable<string> AliasesOf(string written, SyntaxTree tree, Compilation compilation, int depth = 0)
    {
        var ofTree = InTree.GetValue(tree, static z => Alias.Read(z));
        var global = Global.GetValue(compilation, static z => [.. z.SyntaxTrees.SelectMany(static tree => InTree.GetValue(tree, static z => Alias.Read(z))).Where(static z => z.IsGlobal)]);
        return ofTree.Length == 0 && global.Length == 0
            ? []
            : ofTree.Concat(global).Where(z => z.Name == written || z.Name.Length == written.Length + Suffix.Length && z.Name == written + Suffix).SelectMany(z =>
                // One in a namespace can be another name of one outside of it.
                depth == MostAliases || z.Target == written ? [z.Target] : AliasesOf(z.Target, tree, compilation, depth + 1).Prepend(z.Target)
            );
    }

    private sealed record Alias(string Name, string Target, bool IsGlobal)
    {
        public static Alias[] Read(SyntaxTree tree) =>
        [
            .. tree.GetRoot()
                   .DescendantNodes(static z => z is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax)
                   .OfType<UsingDirectiveSyntax>()
                   .Where(static z => z.Alias is { })
                   .Select(static z => new Alias(z.Alias!.Name.Identifier.ValueText, z.NamespaceOrType is NameSyntax target ? NameOf(target) : "", z.GlobalKeyword.RawKind != 0)),
        ];
    }
}
