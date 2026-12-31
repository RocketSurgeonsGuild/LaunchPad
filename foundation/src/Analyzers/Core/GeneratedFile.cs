using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Rocket.Surgery.LaunchPad.Analyzers.Core;

/// <summary>A file a generator writes, as text, for one that makes the text where it reads the symbols.</summary>
/// <param name="HintName">Its hint name.</param>
/// <param name="Text">What it says.</param>
internal sealed record GeneratedFile(string HintName, string Text)
{
    public void AddTo(SourceProductionContext context) => context.AddSource(HintName, SourceText.From(Text, Encoding.UTF8));
}
