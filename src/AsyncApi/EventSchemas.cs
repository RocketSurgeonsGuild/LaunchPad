using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using Bielu.AspNetCore.AsyncApi.Services;
using Bielu.AspNetCore.AsyncApi.Transformers;

using ByteBard.AsyncAPI.Models;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.AspNetCore.AsyncApi;

/// <summary>
///     The schemas of one document. An event, a union and a case of a union each have one of their own under <c>components</c>, named after the
///     type, as the OpenAPI documents name theirs, so a client generator names each type once and never has to invent a name.
/// </summary>
/// <remarks>
///     Bielu writes the schema of a type with everything in it. Only a type that contains itself is referred to, by the key
///     <see cref="AsyncApiOptions.CreateSchemaReferenceId" /> gives it, and Bielu adds that one to the document itself.
/// </remarks>
internal sealed class EventSchemas(AsyncApiDocumentTransformerContext context, AsyncApiOptions options, JsonSerializerOptions json, CancellationToken cancellationToken)
{
    private readonly Dictionary<string, AsyncApiJsonSchema> _components = [with(StringComparer.Ordinal)];

    // An application's own names can be the same for two types; LaunchPad's never are.
    private readonly Dictionary<Type, string> _keys = [];

    // The names of the types that are written where they are used.
    private readonly HashSet<string> _inline = [with(StringComparer.Ordinal)];

    private readonly Queue<(AsyncApiJsonSchema Schema, JsonTypeInfo Type)> _unread = [];

    /// <summary>Makes the schemas of the events, adds those that have a name to the document, and answers what the payload of each event is.</summary>
    public async Task<Dictionary<Type, AsyncApiMultiFormatSchema>> Add(AsyncApiDocument document, IEnumerable<EventListing> events)
    {
        document.Components ??= new();
        document.Components.Schemas ??= new Dictionary<string, AsyncApiMultiFormatSchema>();
        var before = document.Components.Schemas.Keys.ToHashSet(StringComparer.Ordinal);

        var payloads = new Dictionary<Type, AsyncApiMultiFormatSchema>();
        foreach (var listing in events)
        {
            var schema = await Create(listing.EventType).ConfigureAwait(false);
            schema.Deprecated |= listing.Deprecation is { };
            schema.Description ??= listing.Description;
            var type = json.GetTypeInfo(Unwrap(listing.EventType));
            var key = Key(type);
            if (key is { }) _components[key] = schema;
            _unread.Enqueue((schema, type));
            payloads[listing.EventType] = new() { Schema = key is { } ? Reference(key) : schema };
        }

        while (_unread.TryDequeue(out var next)) await Read(next.Schema, next.Type).ConfigureAwait(false);

        // What Bielu added for a type that contains itself, where the only way back to it was through a union: nothing refers to it now.
        foreach (var name in _inline.Where(z => !before.Contains(z))) document.Components.Schemas.Remove(name);
        foreach (var (key, schema) in _components) document.Components.Schemas[key] = new() { Schema = schema };
        return payloads;
    }

    // Finds the unions in a schema, which has the shape of its type.
    private async Task Read(AsyncApiJsonSchema schema, JsonTypeInfo type)
    {
        if (type is { Kind: JsonTypeInfoKind.Union, UnionCases: { Count: > 0 } cases })
        {
            await Cases(schema, cases).ConfigureAwait(false);
            return;
        }

        if (type.PolymorphismOptions is { DerivedTypes: var derived } && schema.AnyOf is { } any)
        {
            for (var index = 0; index < any.Count && index < derived.Count; index++) any[index] = await Member(any[index], derived[index].DerivedType).ConfigureAwait(false);
        }

        if (type.ElementType is { } element)
        {
            if (schema.Items is { } items) schema.Items = await Member(items, element).ConfigureAwait(false);
            if (schema.AdditionalProperties is { } values) schema.AdditionalProperties = await Member(values, element).ConfigureAwait(false);
        }

        if (schema.Properties is not { Count: > 0 } properties) return;
        foreach (var property in type.Properties)
        {
            if (!properties.TryGetValue(property.Name, out var member)) continue;
            properties[property.Name] = await Member(member, property.PropertyType, property.IsGetNullable || property.IsSetNullable).ConfigureAwait(false);
        }
    }

    // System.Text.Json writes the type its cases have in common on the union instead of on each case, and no cases at all when that leaves one
    // of them empty, as it does a record without members. So a case with a name gets a schema made for it alone.
    private async Task Cases(AsyncApiJsonSchema schema, IList<JsonUnionCaseInfo> cases)
    {
        var written = schema.AnyOf is { } any && any.Count == cases.Count ? any : null;
        if (written is null && cases.All(z => Name(json.GetTypeInfo(Unwrap(z.CaseType))) is null)) return;

        var all = new List<AsyncApiJsonSchema>();
        var nullable = false;
        for (var index = 0; index < cases.Count; index++)
        {
            var type = cases[index].CaseType;
            if (await Component(json.GetTypeInfo(Unwrap(type))).ConfigureAwait(false) is { } key)
            {
                all.Add(Reference(key));
                nullable |= cases[index].IsNullable || Unwrap(type) != type;
                continue;
            }

            all.Add(await Member(written?[index] ?? await Create(type).ConfigureAwait(false), type).ConfigureAwait(false));
        }

        if (nullable) all.Add(Null());
        schema.AnyOf = all;
    }

    // A union where it is used: a member, an item, a value or a case without a name of its own.
    private async Task<AsyncApiJsonSchema> Member(AsyncApiJsonSchema schema, Type memberType, bool nullable = false)
    {
        var type = json.GetTypeInfo(Unwrap(memberType));
        // Bielu refers to a type that contains itself, and the schema it added can be from a place that isn't in the document any more.
        var refers = schema is AsyncApiJsonSchemaReference;
        if (( !refers && type.Kind != JsonTypeInfoKind.Union ) || await Component(type).ConfigureAwait(false) is not { } key)
        {
            if (refers) return schema;
            if (Name(type) is { } name) _inline.Add(name);
            await Read(schema, type).ConfigureAwait(false);
            return schema;
        }

        // A reference has no room for what the member says of itself, or for null.
        nullable |= Unwrap(memberType) != memberType;
        var description = refers || schema.Description == _components[key].Description ? null : schema.Description;
        var deprecated = !refers && schema.Deprecated && !_components[key].Deprecated;
        var value = refers ? null : schema.Default;
        return  !nullable && description is null && !deprecated && value is null 
            ?   Reference(key)  
            : (AsyncApiJsonSchema)new()
        {
            Description = description,
            Deprecated = deprecated,
            Default = value,
            OneOf = nullable ? [Null(), Reference(key)] : [],
            AllOf = nullable ? [] : [Reference(key)],
        };
    }

    // The key of the component of a type, made when it is first asked for; null for a type without a name.
    private async Task<string?> Component(JsonTypeInfo type)
    {
        if (Key(type) is not { } key) return null;
        if (_components.ContainsKey(key)) return key;
        var schema = _components[key] = await Create(type.Type).ConfigureAwait(false);
        _unread.Enqueue((schema, type));
        return key;
    }

    private string? Key(JsonTypeInfo type)
    {
        return  _keys.TryGetValue(type.Type, out var known) 
            ? known
            :  Name(type) is { } name ? _keys[type.Type] = UniqueName.Of(name, _keys.ContainsValue) : null;
    }

    // The key Bielu refers to a type that contains itself by.
    private string? Name(JsonTypeInfo type) =>
        options.CreateSchemaReferenceId(type) is { Length: > 0 } name ? char.ToLowerInvariant(name[0]) + UniqueName.Of(name[1..], static _ => false) : null;

    private Task<AsyncApiJsonSchema> Create(Type type) => context.GetOrCreateSchemaAsync(type, cancellationToken);

    private static AsyncApiJsonSchemaReference Reference(string key) => new($"#/components/schemas/{key}");

    private static AsyncApiJsonSchema Null() => new() { Type = SchemaType.Null };

    private static Type Unwrap(Type type) => Nullable.GetUnderlyingType(type) ?? type;
}
