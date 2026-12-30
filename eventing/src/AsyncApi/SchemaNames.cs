using System.Text.Json.Serialization.Metadata;

using Bielu.AspNetCore.AsyncApi.Services;

namespace Rocket.Surgery.LaunchPad.AspNetCore.AsyncApi;

/// <summary>
///     Names the schemas of one document, as the OpenAPI documents name theirs: a nested type (<c>Rockets.Retired</c>) after its container too.
///     Two types that would have one name, in two namespaces for example, get a number, in the order the document meets them.
/// </summary>
internal sealed class SchemaNames
{
    private readonly Lock _lock = new();
    private readonly Dictionary<Type, string> _names = [];
    private readonly HashSet<string> _taken = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>The name of a type's schema, or null for one that has none of its own.</summary>
    public string? For(JsonTypeInfo typeInfo)
    {
        var type = Nullable.GetUnderlyingType(typeInfo.Type) ?? typeInfo.Type;
        if (AsyncApiOptions.CreateDefaultSchemaReferenceId(typeInfo) is not { Length: > 0 } name) return null;
        if (type is { DeclaringType: { } container, IsGenericType: false }) name = container.Name + type.Name;
        lock (_lock)
        {
            if (_names.TryGetValue(type, out var known)) return known;
            var unique = UniqueName.Of(name, _taken.Contains);
            _taken.Add(unique);
            return _names[type] = unique;
        }
    }
}
