using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Rocket.Surgery.LaunchPad.Analyzers;

/// <summary>
///     What the start of a generated file takes from the declaration it completes, as text, so a generator can read it in its transform and
///     compare it by value.
/// </summary>
/// <param name="Usings">The declaring file's using directives as written, or null for none.</param>
/// <param name="AddedUsings">The namespaces to import that the declaring file doesn't.</param>
/// <param name="Namespace">The declaration's namespace, or null for the global one.</param>
/// <param name="ContainingTypes">The types the declaration is nested in, outermost first, as their declaration lines.</param>
internal sealed record GeneratedFileFrame(string? Usings, EquatableArray<string> AddedUsings, string? Namespace, EquatableArray<string> ContainingTypes)
{
    /// <summary>The line ending of these files: what <c>NormalizeWhitespace</c> writes.</summary>
    public const string EndOfLine = SyntaxLayout.DefaultEndOfLine;

    /// <summary>Reports each type around <paramref name="type" /> that isn't partial (LPAD0001), innermost first.</summary>
    public static void ReportNotPartial(INamedTypeSymbol type, ICollection<DiagnosticInfo> diagnostics)
    {
        if (type.ContainingType is not { } containing) return;
        foreach (var notPartial in Generation.ContainingTypes.NotPartial(containing))
        {
            diagnostics.Add(DiagnosticInfo.Create(GeneratorDiagnostics.MustBePartial, LocationInfo.From(notPartial), notPartial.MetadataName()));
        }
    }

    /// <summary>The modifiers of a declaration as written, each followed by a space.</summary>
    public static string Modifiers(SyntaxTokenList modifiers) => string.Concat(modifiers.Select(static modifier => modifier.Text + " "));

    /// <summary>
    ///     Reads the frame of <paramref name="declaration" />, importing <paramref name="namespaces" /> the file doesn't, and reports each
    ///     containing type that isn't partial (LPAD0001), innermost first.
    /// </summary>
    public static GeneratedFileFrame Read(
        TypeDeclarationSyntax declaration,
        INamedTypeSymbol symbol,
        IEnumerable<string> namespaces,
        ICollection<DiagnosticInfo> diagnostics
    )
    {
        var usings = declaration.SyntaxTree.GetCompilationUnitRoot().Usings;
        var written = usings.Count == 0 ? null : declaration.SyntaxTree.GetText().ToString(TextSpan.FromBounds(usings[0].FullSpan.Start, usings[^1].FullSpan.End));

        // A namespace the file already imports isn't imported again. An alias of one doesn't import it.
        var imported = new HashSet<string?>(StringComparer.Ordinal);
        foreach (var directive in usings)
        {
            if (directive.Alias is null && directive.StaticKeyword.IsKind(SyntaxKind.None)) imported.Add(directive.Name?.ToString());
        }

        var added = new List<string>();
        foreach (var name in namespaces)
        {
            if (!string.IsNullOrWhiteSpace(name) && imported.Add(name)) added.Add(name);
        }

        ReportNotPartial(symbol, diagnostics);
        return new(
            written,
            added.ToEquatableArray(),
            symbol.ContainingNamespace.IsGlobalNamespace ? null : symbol.ContainingNamespace.ToDisplayString(),
            Generation.ContainingTypes.Declarations(symbol)
        );
    }
}

internal static class GeneratedFileFrames
{
    /// <summary>
    ///     The start of a file for a partial part of a declaration: <c>#nullable enable</c>, the disabled warnings, the usings, the namespace
    ///     and the types the declaration is nested in, each opened, all from <paramref name="frame" />. <see cref="CloseFile" /> closes them.
    /// </summary>
    /// <remarks>
    ///     The declaring file's usings are copied as the user wrote them, so they are laid out from their syntax, read again from the text the
    ///     frame keeps; this runs only when the frame or what follows it changed.
    /// </remarks>
    public static void OpenFile(this SourceWriter writer, GeneratedFileFrame frame)
    {
        writer.Line("#nullable enable");
        writer.Line("#pragma warning disable " + SyntaxExtensions.DisabledWarningsText);
        var usings = frame.Usings is { } written ? SyntaxFactory.ParseCompilationUnit(written).Usings : default;
        foreach (var added in frame.AddedUsings) usings = usings.Add(SyntaxFactory.UsingDirective(SyntaxFactory.ParseName(added)));
        if (usings.Count > 0)
        {
            // The shared header replaces what led the first using, as it did when it was the file's leading trivia.
            var first = usings[0].WithLeadingTrivia();
            writer.Raw(SyntaxLayout.ToText(SyntaxFactory.CompilationUnit().WithUsings(usings.Replace(usings[0], first)), GeneratedFileFrame.EndOfLine)).Line().Line();
        }

        if (frame.Namespace is { } @namespace) writer.Open("namespace " + @namespace);
        foreach (var containingType in frame.ContainingTypes) writer.Open(containingType);
    }

    /// <summary>Closes what <see cref="OpenFile" /> opened and restores the warnings and nullable context.</summary>
    public static void CloseFile(this SourceWriter writer, GeneratedFileFrame frame)
    {
        for (var i = frame.Namespace is null ? 0 : -1; i < frame.ContainingTypes.Length; i++) writer.Close();
        writer.Line("#pragma warning restore " + SyntaxExtensions.DisabledWarningsText);
        writer.Line("#nullable restore");
    }
}
