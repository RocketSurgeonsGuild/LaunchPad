using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Rocket.Surgery.LaunchPad.Analyzers;

/// <summary>A file a generator writes, as text, for one that makes the text where it reads the symbols.</summary>
/// <param name="HintName">Its hint name.</param>
/// <param name="Text">What it says.</param>
internal sealed record GeneratedFile(string HintName, string Text)
{
    /// <summary>
    ///     The hint name of a declaration's source: its file name, the names of the types it is nested in and its own, then
    ///     <paramref name="suffix" />.
    /// </summary>
    public static string HintNameRelativeTo(TypeDeclarationSyntax declaration, string suffix) =>
        $"{Path.GetFileNameWithoutExtension(declaration.SyntaxTree.FilePath)}_{string.Join("_", declaration.GetParentDeclarationsWithSelf().Reverse().Select(z => z.Identifier.Text))}_{suffix}";

    public void AddTo(SourceProductionContext context) => context.AddSource(HintName, SourceText.From(Text, Encoding.UTF8));
}
