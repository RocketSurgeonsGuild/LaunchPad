using Microsoft.CodeAnalysis;
using Rocket.Surgery.LaunchPad.Analyzers.Api;

namespace Rocket.Surgery.LaunchPad.Analyzers.Events;

/// <summary>
///     Emits the attributes an application declares its events with, in post-initialization, so the event host generators can bind them with
///     ForAttributeWithMetadataName.
/// </summary>
/// <remarks>The <c>EmbeddedAttribute</c> and the audiences they use are <see cref="AttributesGenerator" />'s, which runs in the same projects.</remarks>
[Generator]
public sealed class EventAttributesGenerator : IIncrementalGenerator
{
    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context) =>
        context.RegisterPostInitializationOutput(
            static output => output.AddSource("Rocket.Surgery.LaunchPad.Events.Attributes.g.cs", EventAttributeSources.Attributes)
        );
}
