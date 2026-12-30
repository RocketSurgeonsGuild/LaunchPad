using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts;

/// <summary>Adds the <c>partial</c> (and, for Minimal API hosts, <c>static</c>) modifiers that LPAD1010 asks for.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MakeHostPartialCodeFix))]
[Shared]
public sealed class MakeHostPartialCodeFix : CodeFixProvider
{
    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [ApiDiagnostics.HostMustBePartial.Id];

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc />
    public override Task RegisterCodeFixesAsync(CodeFixContext context) => PartialHosts.RegisterAsync(context, "operation host");
}
