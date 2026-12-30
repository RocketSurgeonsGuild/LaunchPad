using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using Bielu.AspNetCore.AsyncApi.Services;
using Bielu.AspNetCore.AsyncApi.Transformers;

using ByteBard.AsyncAPI.Models;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.AspNetCore.AsyncApi;

/// <summary>
///     The schemas of one document. Every type with a name has one of its own under <c>components</c>, named as the OpenAPI documents name
///     theirs, and is referred to wherever it is used, so a client generator names each type once and never has to invent a name. Simple values
///     (text, numbers, dates), collections and dictionaries have no name, there or here, and are written in place.
/// </summary>
/// <remarks>
///     Bielu writes the schema of a type with everything in it. Only a type that contains itself is referred to, by the key
///     <see cref="AsyncApiOptions.CreateSchemaReferenceId" /> gives it, and Bielu adds that one to the document itself.
/// </remarks>
internal sealed class EventSchemas(AsyncApiDocumentTransformerContext context, AsyncApiOptions options, JsonSerializerOptions json, CancellationToken cancellationToken)
{
    private readonly Dictionary<string, AsyncApiJsonSchema> _components = [with(StringComparer.Ordinal)];

    // An application's own names can be the same for two types; LaunchPad's never are.
    private readonly Dictionary<(Type Type, Type? Base), string> _keys = [];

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
            var key = Name(type) is { } name ? Key(type, null, name) : null;
            if (key is { }) _components[key] = schema;
            _unread.Enqueue((schema, type));
            payloads[listing.EventType] = new() { Schema = key is { } ? Reference(key) : schema };
        }

        while (_unread.TryDequeue(out var next)) await Read(next.Schema, next.Type).ConfigureAwait(false);

        // Bielu added a schema for each type that contains itself, which is one of these too, or one nothing refers to.
        foreach (var added in document.Components.Schemas.Keys.Where(z => !before.Contains(z)).ToArray()) document.Components.Schemas.Remove(added);
        foreach (var (key, schema) in _components) document.Components.Schemas[key] = new() { Schema = schema };
        return payloads;
    }

    // Puts a reference in place of every type with a name in a schema, which has the shape of its type.
    private async Task Read(AsyncApiJsonSchema schema, JsonTypeInfo type)
    {
        if (type is { Kind: JsonTypeInfoKind.Union, UnionCases: { Count: > 0 } cases })
        {
            await Cases(schema, cases).ConfigureAwait(false);
            return;
        }

        if (type.PolymorphismOptions is { DerivedTypes: var derived } && schema.AnyOf is { } any)
        {
            for (var index = 0; index < any.Count; index++)
            {
                // A base type that can be written itself comes last, and Bielu refers to the schema this is for it.
                any[index] = any[index] is AsyncApiJsonSchemaReference
                    ? await Member(any[index], type.Type).ConfigureAwait(false)
                    : Derived(any[index], schema.Type, type, json.GetTypeInfo(derived[index].DerivedType));
            }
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
            // A converter of the member's own writes it another way than its type.
            if (property.CustomConverter is { }) continue;
            properties[property.Name] = await Member(member, property.PropertyType, property).ConfigureAwait(false);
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

    // A type derived from another is written with its discriminator, so it has another schema there than where it is used itself. It is named
    // after both types, as in the OpenAPI documents.
    private AsyncApiJsonSchema Derived(AsyncApiJsonSchema schema, SchemaType? shared, JsonTypeInfo baseType, JsonTypeInfo type)
    {
        _unread.Enqueue((schema, type));
        if (Name(type) is not { } name || Name(baseType) is not { } first) return schema;
        var key = Key(type, baseType, first + char.ToUpperInvariant(name[0]) + name[1..]);
        // System.Text.Json writes the type they have in common on the base.
        schema.Type ??= shared;
        _components[key] = schema;
        return Reference(key);
    }

    // What a type is where it is used: a member, an item, a value or a case without a name.
    private async Task<AsyncApiJsonSchema> Member(AsyncApiJsonSchema schema, Type memberType, JsonPropertyInfo? property = null)
    {
        var type = json.GetTypeInfo(Unwrap(memberType));
        if (await Component(type).ConfigureAwait(false) is not { } key)
        {
            if (schema is not AsyncApiJsonSchemaReference) await Read(schema, type).ConfigureAwait(false);
            return schema;
        }

        // A reference has no room for what the member says of itself, or for null.
        var nullable = Unwrap(memberType) != memberType || property is { IsGetNullable: true } or { IsSetNullable: true };
        var own = Own(schema, _components[key], property);
        if (own is null && !nullable) return Reference(key);
        own ??= new();
        // Not oneOf, which null fails when the type may be null itself, as a union with a nullable case may.
        if (nullable) own.AnyOf = [Null(), Reference(key)];
        else own.AllOf = [Reference(key)];
        return own;
    }

    // What a member says that its type doesn't; null when that is nothing.
    private static AsyncApiJsonSchema? Own(AsyncApiJsonSchema member, AsyncApiJsonSchema type, JsonPropertyInfo? property)
    {
        // Bielu writes only a reference for a member that leads back to the type that declares it.
        if (member is AsyncApiJsonSchemaReference)
        {
            member = new() { Description = property?.AttributeProvider?.GetCustomAttributes(false).OfType<DescriptionAttribute>().LastOrDefault()?.Description };
        }

        var any = false;
        var own = new AsyncApiJsonSchema
        {
            Title = Of(static z => z.Title),
            Description = Of(static z => z.Description),
            Default = Of(static z => z.Default),
            Deprecated = Of(static z => z.Deprecated ? true : (bool?)null) ?? false,
            ReadOnly = Of(static z => z.ReadOnly ? true : (bool?)null) ?? false,
            WriteOnly = Of(static z => z.WriteOnly ? true : (bool?)null) ?? false,
            Format = Of(static z => z.Format),
            Pattern = Of(static z => z.Pattern),
            MinLength = Of(static z => z.MinLength),
            MaxLength = Of(static z => z.MaxLength),
            Minimum = Of(static z => z.Minimum),
            Maximum = Of(static z => z.Maximum),
            ExclusiveMinimum = Of(static z => z.ExclusiveMinimum),
            ExclusiveMaximum = Of(static z => z.ExclusiveMaximum),
            MultipleOf = Of(static z => z.MultipleOf),
            MinItems = Of(static z => z.MinItems),
            MaxItems = Of(static z => z.MaxItems),
            UniqueItems = Of(static z => z.UniqueItems),
        };
        // An application's schema transformer can have added these.
        if (member.Examples is { Count: > 0 } examples && type.Examples is not { Count: > 0 })
        {
            own.Examples = examples;
            any = true;
        }

        foreach (var (name, value) in member.Extensions?.Where(z => type.Extensions?.ContainsKey(z.Key) != true) ?? [])
        {
            own.Extensions[name] = value;
            any = true;
        }

        return any ? own : null;

        T? Of<T>(Func<AsyncApiJsonSchema, T?> value)
        {
            var said = value(member);
            if (said is null || EqualityComparer<T?>.Default.Equals(said, value(type))) return default;
            any = true;
            return said;
        }
    }

    // The key of the component of a type, made when it is first asked for; null for a type without a name.
    private async Task<string?> Component(JsonTypeInfo type)
    {
        if (Name(type) is not { } name) return null;
        var key = Key(type, null, name);
        if (_components.ContainsKey(key)) return key;
        var schema = _components[key] = await Create(type.Type).ConfigureAwait(false);
        _unread.Enqueue((schema, type));
        return key;
    }

    // The key of a type, or of a type as one derived from another, which stays the same however often it is asked for.
    private string Key(JsonTypeInfo type, JsonTypeInfo? baseType, string name) =>
        _keys.TryGetValue((type.Type, baseType?.Type), out var known) ? known : _keys[(type.Type, baseType?.Type)] = UniqueName.Of(name, _keys.ContainsValue);

    // The key Bielu refers to a type that contains itself by.
    private string? Name(JsonTypeInfo type) =>
        options.CreateSchemaReferenceId(type) is { Length: > 0 } name ? char.ToLowerInvariant(name[0]) + UniqueName.Of(name[1..], static _ => false) : null;

    private Task<AsyncApiJsonSchema> Create(Type type) => context.GetOrCreateSchemaAsync(type, cancellationToken);

    private static AsyncApiJsonSchemaReference Reference(string key) => new($"#/components/schemas/{key}");

    private static AsyncApiJsonSchema Null() => new() { Type = SchemaType.Null };

    private static Type Unwrap(Type type) => Nullable.GetUnderlyingType(type) ?? type;
}
