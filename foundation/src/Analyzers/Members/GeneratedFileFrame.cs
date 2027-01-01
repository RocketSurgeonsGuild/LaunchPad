using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Members;

/// <summary>
///     What a file with a part of a type opens around it, as text, so a generator can read it in its transform and compare it by value. What
///     is in the file names every type from the global namespace on, which no namespace or type of the application can hide. It imports only what
///     copied code needs and what can't be named so yet (<see cref="FileImports" />).
/// </summary>
/// <param name="Namespace">The namespace of the type, or null for the global one.</param>
/// <param name="ContainingTypes">The types the type is nested in, outermost first, as their declaration lines.</param>
/// <param name="HasAttributes">Whether this part has the attributes of a generated type, which only one part can have.</param>
/// <param name="Declaration">The declaration line of the part.</param>
internal sealed record GeneratedFileFrame(string? Namespace, EquatableArray<string> ContainingTypes, bool HasAttributes, string Declaration)
{
    /// <summary>The line ending of these files.</summary>
    public const string EndOfLine = "\r\n";

    /// <summary>
    ///     Reads the frame of a part of <paramref name="type" />, and reports each type around it that isn't partial (LPAD0001), innermost first.
    /// </summary>
    /// <param name="type">The type that gets a part.</param>
    /// <param name="declaration">The declaration whose modifiers the part repeats.</param>
    /// <param name="hasAttributes">Whether no other generator gives the type a part with attributes.</param>
    /// <param name="diagnostics">Gets what is reported.</param>
    /// <param name="bases">What the part adds to the base list.</param>
    public static GeneratedFileFrame Read(INamedTypeSymbol type, TypeDeclarationSyntax declaration, bool hasAttributes, ICollection<DiagnosticInfo> diagnostics, params string[] bases)
    {
        if (type.ContainingType is { } containing)
        {
            foreach (var notPartial in Generation.ContainingTypes.NotPartial(containing))
            {
                diagnostics.Add(DiagnosticInfo.Create(GeneratorDiagnostics.MustBePartial, LocationInfo.From(notPartial), notPartial.ToDisplayString()));
            }
        }

        var isStruct = declaration is RecordDeclarationSyntax record && record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword);
        return new(
            type.ContainingNamespace.IsGlobalNamespace ? null : type.ContainingNamespace.ToDisplayString(),
            Generation.ContainingTypes.Declarations(type),
            hasAttributes,
            string.Concat(declaration.Modifiers.Select(static modifier => modifier.Text + " "))
          + ( isStruct ? "record struct " : declaration is RecordDeclarationSyntax ? "record " : "class " )
          + Generation.ContainingTypes.SelfReference(type)
          + ( bases.Length == 0 ? "" : " : " + string.Join(", ", bases) )
        );
    }

    /// <summary>Each line once, and an empty one after them.</summary>
    public static IEnumerable<string> Lines(IEnumerable<string> lines)
    {
        string[] distinct = [.. lines.Distinct(StringComparer.Ordinal)];
        return distinct.Length == 0 ? [] : distinct.Append("");
    }

    /// <summary>
    ///     Whether <c>[InheritFrom]</c> or <c>[Mutable]</c> writes a part of the type. It has the attributes of a generated type, which can't be on
    ///     a second part.
    /// </summary>
    public static bool HasPartOfAttribute(INamedTypeSymbol type) =>
        type.MayHave("InheritFrom", "Mutable")
     && type.GetAttributes().Any(static attribute => InheritFromMembers.IsInheritFrom(attribute) || MutableMembers.IsMutable(attribute));
}

internal static class GeneratedFileFrames
{
    /// <summary>
    ///     The start of a file with a part of a type: <c>#nullable enable</c>, the disabled warnings, the namespace, the types it is nested in and
    ///     the part itself, each opened. <see cref="CloseFile" /> closes them.
    /// </summary>
    /// <param name="writer">The writer.</param>
    /// <param name="frame">What to open.</param>
    /// <param name="attributes">Attributes of the part, beside those of a generated type.</param>
    public static void OpenFile(this SourceWriter writer, GeneratedFileFrame frame, string? attributes = null) => writer.OpenFile(frame, [], [], attributes);

    /// <summary>The start of a file, as the other one writes it, whose part has code of the application that is copied into it.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="frame">What to open.</param>
    /// <param name="header">Lines before the namespace: directives, and what the code imports.</param>
    /// <param name="imports">Lines in the namespace, before the type: what the code finds before what the header imports.</param>
    /// <param name="attributes">Attributes of the part, beside those of a generated type.</param>
    public static void OpenFile(this SourceWriter writer, GeneratedFileFrame frame, IEnumerable<string> header, IEnumerable<string> imports, string? attributes = null)
    {
        writer.Line("#nullable enable");
        writer.Line("#pragma warning disable " + DisabledWarnings);
        foreach (var line in header) writer.Line(line);
        if (frame.Namespace is { } @namespace) writer.Open("namespace " + @namespace);
        foreach (var line in imports) writer.Line(line);
        foreach (var containingType in frame.ContainingTypes) writer.Open(containingType);
        if (frame.HasAttributes) writer.Line(Helpers.CompilerGeneratedText);
        if (attributes is { }) writer.Line(attributes);
        writer.Open(frame.Declaration);
    }

    /// <summary>Closes what <c>OpenFile</c> opened and restores the warnings and nullable context.</summary>
    public static void CloseFile(this SourceWriter writer, GeneratedFileFrame frame)
    {
        var opened = frame.ContainingTypes.Length + ( frame.Namespace is null ? 1 : 2 );
        for (var i = 0; i < opened; i++) writer.Close();
        writer.Line("#pragma warning restore " + DisabledWarnings);
        writer.Line("#nullable restore");
    }

    private const string DisabledWarnings = "CA1002, CA1034, CA1822, CS0105, CS0612, CS0618, CS1573, CS1591, CS8602, CS8603, CS8618, CS8669";
}
