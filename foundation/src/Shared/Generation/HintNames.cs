using System.Globalization;

using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Generation;

/// <summary>
///     The names of the files the generators write for a declaration, unique by themselves. Roslyn refuses a name with the <c>@</c> of a keyword
///     (<c>My.@event.Launch</c>) and two names that differ in case only (<c>Sku</c> and <c>SKU</c>), and the generator then writes nothing at all.
/// </summary>
/// <remarks>
///     A name follows from the declaration alone, never from what else the project has: another type must not rename a file. So every name ends
///     with a hash of what it is made from, which tells names apart that read the same. Only the parts of one type are counted.
/// </remarks>
internal static class HintNames
{
    /// <summary>The name of a file: <c>Sample.Launch.MinimalApi.1f0c37ab.g.cs</c>.</summary>
    /// <param name="fullyQualifiedName">The full name of the type it is for, with or without <c>global::</c>.</param>
    /// <param name="content">What it holds, and for which other type if the first can have several.</param>
    /// <param name="part">Which part of the type it is for, counted from 1, where each one can have a file.</param>
    /// <param name="about">The full name of the other type, where <paramref name="content" /> has no more than a short one.</param>
    public static string Of(string fullyQualifiedName, string content, int part = 1, string about = "")
    {
        var name = Readable(fullyQualifiedName) + "." + Readable(content) + ( part == 1 ? "" : "." + part.ToString(CultureInfo.InvariantCulture) );
        return name + "." + Hash(fullyQualifiedName + "|" + content + ( about.Length == 0 ? "" : "|" + about )).ToString("x8", CultureInfo.InvariantCulture) + ".g.cs";
    }

    /// <summary>The name of a file for one part of a type: a type in several files can get one for each of them.</summary>
    /// <param name="type">The type.</param>
    /// <param name="declaration">The part, or <see langword="null" /> for the first.</param>
    /// <param name="content">What the file holds.</param>
    public static string Of(INamedTypeSymbol type, SyntaxNode? declaration, string content)
    {
        var part = 1;
        foreach (var reference in type.DeclaringSyntaxReferences)
        {
            if (declaration is null || reference.SyntaxTree == declaration.SyntaxTree && reference.Span == declaration.Span) break;
            part++;
        }

        return Of(type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), content, part);
    }

    // The end of a long name: a file's name has 255 characters at most, and a path on Windows often no more than 260.
    private static string Readable(string name)
    {
        var readable = new string([.. name.Replace("global::", "").Where(static c => c != '@').Select(static c => char.IsLetterOrDigit(c) || c == '.' ? c : '_')]);
        return readable.Length <= MaxLength ? readable : readable[^MaxLength..].TrimStart('.');
    }

    private const int MaxLength = 80;

    // FNV-1a: string.GetHashCode is another number in every process, and the name has to be the same in every build.
    private static uint Hash(string text)
    {
        var hash = 2166136261u;
        foreach (var c in text)
        {
            hash = unchecked(( hash ^ (byte)c ) * 16777619u);
            hash = unchecked(( hash ^ (byte)( c >> 8 ) ) * 16777619u);
        }

        return hash;
    }
}
