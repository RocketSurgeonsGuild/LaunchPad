using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Rocket.Surgery.LaunchPad.Analyzers.Core;

/// <summary>What a fix all of LaunchPad's own is asked to fix, where Roslyn's can't merge the single fixes: each writes the same thing again.</summary>
internal static class FixAllDiagnostics
{
    /// <summary>The scopes <see cref="OfAsync" /> knows.</summary>
    public static ImmutableArray<FixAllScope> Scopes { get; } = [FixAllScope.Document, FixAllScope.Project, FixAllScope.Solution];

    /// <summary>The diagnostics in the scope of the fix all.</summary>
    public static async Task<IEnumerable<Diagnostic>> OfAsync(FixAllContext context)
    {
        // An if chain, not a switch, so no analyzer asks for the other scopes as cases.
        if (context.Scope == FixAllScope.Document) return context.Document is { } document ? await context.GetDocumentDiagnosticsAsync(document).ConfigureAwait(false) : [];
        if (context.Scope == FixAllScope.Project) return await context.GetAllDiagnosticsAsync(context.Project).ConfigureAwait(false);
        if (context.Scope != FixAllScope.Solution) return [];
        var perProject = await Task.WhenAll(context.Solution.Projects.Select(context.GetAllDiagnosticsAsync)).ConfigureAwait(false);
        return perProject.SelectMany(static z => z);
    }
}
