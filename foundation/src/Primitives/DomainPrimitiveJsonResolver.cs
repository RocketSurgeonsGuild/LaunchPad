using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Rocket.Surgery.LaunchPad.Primitives.Advanced;

/// <summary>
///     Answers for domain primitives with the JSON metadata of a value that its own converter reads and writes, and for no other type. A JSON
///     context sees the converter of a domain primitive only in another assembly: the System.Text.Json source generator doesn't see what the
///     domain primitive generator writes into a type of the same project, and takes such a type for an object. Put first in the resolver chain
///     of JSON options, this answers before the context does.
/// </summary>
/// <remarks>
///     The registry an application gets (<c>LaunchPadPrimitives.JsonResolver</c>) fills one in with every domain primitive and value object the
///     application declares or references.
/// </remarks>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class DomainPrimitiveJsonResolver : IJsonTypeInfoResolver
{
    private readonly Dictionary<Type, Func<JsonSerializerOptions, JsonTypeInfo>> _byType = [];

    /// <summary>
    ///     Adds a domain primitive and the converter the generator wrote for it.
    /// </summary>
    /// <typeparam name="T">The domain primitive.</typeparam>
    /// <typeparam name="TConverter">Its JSON converter.</typeparam>
    public void Visit<T, TConverter>()
        where TConverter : JsonConverter<T>, new() =>
        _byType[typeof(T)] = static options => JsonMetadataServices.CreateValueInfo<T>(options, new TConverter());

    /// <inheritdoc />
    public JsonTypeInfo? GetTypeInfo(Type type, JsonSerializerOptions options) => _byType.TryGetValue(type, out var create) ? create(options) : null;
}
