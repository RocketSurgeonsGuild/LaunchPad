using System.Collections.Frozen;

using Bielu.AspNetCore.AsyncApi.Attributes;
using Bielu.AspNetCore.AsyncApi.Models.Metadata;
using Bielu.AspNetCore.AsyncApi.Services;

namespace Rocket.Surgery.LaunchPad.AspNetCore.AsyncApi;

/// <summary>
///     Finds nothing. Bielu's default looks through the application's assemblies for its attributes, which native AOT can't, and LaunchPad's
///     documents describe only the events an event host lists.
/// </summary>
internal sealed class NoAsyncApiMetadata : IAsyncApiMetadataProvider
{
    /// <inheritdoc />
    public IEnumerable<AsyncApiTypeMetadata> GetMetadata(string documentName) => [];

    /// <inheritdoc />
    public IReadOnlyDictionary<Type, MessageAttribute> GetPayloadMessageAttributes() => FrozenDictionary<Type, MessageAttribute>.Empty;
}
