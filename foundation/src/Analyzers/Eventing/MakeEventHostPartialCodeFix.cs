using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Rocket.Surgery.LaunchPad.Analyzers.Core;

namespace Rocket.Surgery.LaunchPad.Analyzers.Eventing;

/// <summary>Adds the <c>static</c> and <c>partial</c> modifiers that LPAD4001 asks for.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MakeEventHostPartialCodeFix))]
[Shared]
public sealed class MakeEventHostPartialCodeFix : CodeFixProvider
{
    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = [EventDiagnostics.HostMustBeStaticPartial.Id];

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc />
    public override Task RegisterCodeFixesAsync(CodeFixContext context) => PartialHosts.RegisterAsync(context, "event host");
}
