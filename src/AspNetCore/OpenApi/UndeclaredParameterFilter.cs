using System.Collections.Frozen;
using System.ComponentModel;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Primitives;
using Microsoft.OpenApi;

namespace Rocket.Surgery.LaunchPad.AspNetCore.OpenApi;

/// <summary>
///     Describes a parameter whose type no JSON context declares (<see cref="UndeclaredParameter" />) by what the endpoint takes for it: the names of
///     an enum's members as they are in C#, a number, an array of either, and a string for a type that is parsed from one.
/// </summary>
internal sealed class UndeclaredParameterFilter : IOpenApiSchemaTransformer
{
    // The numbers LaunchPad's own context has no metadata for, each with one it has, and the format ASP.NET Core gives it.
    private static readonly FrozenDictionary<Type, (Type Like, string? Format)> Numbers = new Dictionary<Type, (Type, string?)>
    {
        [typeof(sbyte)] = (typeof(int), null),
        [typeof(ushort)] = (typeof(int), "uint16"),
        [typeof(uint)] = (typeof(int), "uint32"),
        [typeof(ulong)] = (typeof(int), "uint64"),
        [typeof(Int128)] = (typeof(int), null),
        [typeof(UInt128)] = (typeof(int), null),
        [typeof(BigInteger)] = (typeof(int), null),
        [typeof(Half)] = (typeof(double), null),
    }.ToFrozenDictionary();

    public async Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        if (!UndeclaredParameterTypes.Has(context.JsonTypeInfo)) return;
        if (context.ParameterDescription is not UndeclaredParameter parameter)
        {
            throw new NotSupportedException($"No JSON context declares {context.JsonTypeInfo.Type}, the type of a body or a response.");
        }

        var described = await Describe(parameter.DeclaredType, parameter.ModelMetadata, parameter.IsParsed, context, cancellationToken).ConfigureAwait(false);
        // What a route constraint or a validation attribute says of the parameter is there already.
        if (schema.Type is null)
        {
            schema.Type = described.Type;
            schema.Enum = described.Enum;
            schema.Pattern ??= described.Pattern;
            schema.Format ??= described.Format;
            schema.Items = described.Items;
            schema.AdditionalProperties = described.AdditionalProperties;
        }
        else if (schema.Type == described.Type)
        {
            // {state:alpha} is a string too, {state:int} isn't one of the names.
            schema.Enum ??= described.Enum;
        }

        schema.Description ??= described.Description;
        schema.Deprecated |= described.Deprecated;
        if (schema.Default is JsonValue value && value.GetValueKind() == JsonValueKind.Number) schema.Default = Name(parameter.DeclaredType, value) ?? schema.Default;
        if (described.Type != JsonSchemaType.Array) return;
        // ASP.NET Core takes the length of what it doesn't know is an array for that of a string.
        (schema.MinItems, schema.MaxItems, schema.MinLength, schema.MaxLength) = (schema.MinItems ?? schema.MinLength, schema.MaxItems ?? schema.MaxLength, null, null);
    }

    private static async Task<OpenApiSchema> Describe(Type declared, ModelMetadata? metadata, bool isParsed, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = Nullable.GetUnderlyingType(declared) ?? declared;
        if (type.IsEnum) return DescribeEnum(type, isParsed);
        if (Numbers.TryGetValue(type, out var number))
        {
            var like = await context.GetOrCreateSchemaAsync(number.Like, null, cancellationToken).ConfigureAwait(false);
            // It may be the schema of a component of the document, which this isn't.
            return new() { Type = like.Type, Pattern = like.Pattern, Format = number.Format };
        }

        if (type == typeof(StringValues)) return new() { Type = JsonSchemaType.Array, Items = new OpenApiSchema { Type = JsonSchemaType.String } };
        // MVC reads it from base 64, a Minimal API endpoint reads an array of numbers.
        if (type == typeof(byte[]) && !isParsed) return new() { Type = JsonSchemaType.String, Format = "byte" };
        // A Minimal API endpoint reads no other collection than an array, and its metadata says nothing of the items.
        var itemMetadata = isParsed ? null : metadata?.ElementMetadata;
        if (( type.GetElementType() ?? itemMetadata?.ModelType ) is { } item)
        {
            // A dictionary: value[key]=1
            return  !isParsed && item is { IsGenericType: true, GenericTypeArguments: [_, var value] } && IsDictionary(type) 
                ?   new()
                {
                    Type = JsonSchemaType.Object,
                    AdditionalProperties = await DescribeItem(value, itemMetadata?.Properties["Value"], isParsed, context, cancellationToken).ConfigureAwait(false),
                }  
                :   new() { Type = JsonSchemaType.Array, Items = await DescribeItem(item, itemMetadata, isParsed, context, cancellationToken).ConfigureAwait(false) };
        }

        // An object MVC binds with a model binder of the application, or that has nothing to bind: only the binder knows what it takes.
        return !isParsed && metadata is { } && IsObject(metadata) ? new() : new() { Type = JsonSchemaType.String };
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Only of a parameter of MVC, which doesn't support trimming.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Only of a parameter of MVC, which doesn't support native AOT.")]
    private static bool IsObject(ModelMetadata metadata) => metadata.IsComplexType;

    // Not a list of pairs, whose keys and values MVC binds as members of the items.
    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "Only of a parameter of MVC, which doesn't support trimming.")]
    private static bool IsDictionary(Type type) =>
        type.GetInterfaces()
            .Prepend(type)
            .Any(static z => z.IsGenericType && ( z.GetGenericTypeDefinition() == typeof(IDictionary<,>) || z.GetGenericTypeDefinition() == typeof(IReadOnlyDictionary<,>) ));

    private static async Task<IOpenApiSchema> DescribeItem(Type type, ModelMetadata? metadata, bool isParsed, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var value = Nullable.GetUnderlyingType(type) ?? type;
        var schema = !value.IsEnum && context.JsonTypeInfo.Options.TryGetTypeInfo(value, out _)
            ? await context.GetOrCreateSchemaAsync(value, null, cancellationToken).ConfigureAwait(false)
            : await Describe(type, metadata, isParsed, context, cancellationToken).ConfigureAwait(false);
        if (value == type) return schema;
        // An empty value among the others.
        schema.Enum?.Add(null!);
        return AssignedSchemaFilter.Nullable(schema);
    }

    // Both Minimal APIs and MVC parse the names in C#, whatever a JSON converter would write, and the numbers behind them.
    private static OpenApiSchema DescribeEnum(Type type, bool isParsed)
    {
        // Several names of a flags enum are one value too, and a type converter of the enum's own, which MVC uses, may take other names.
        var isOpen = type.IsDefined(typeof(FlagsAttribute), false) || ( !isParsed && type.IsDefined(typeof(TypeConverterAttribute), false) );
        return new()
        {
            Type = JsonSchemaType.String,
            Enum = !isOpen && Enum.GetNames(type) is { Length: > 0 } names ? [.. names.Select(static z => (JsonNode)JsonValue.Create(z))] : null,
            Description = type.GetCustomAttribute<DescriptionAttribute>(false)?.Description,
            Deprecated = type.IsDefined(typeof(ObsoleteAttribute), false),
        };
    }

    // The default value of a nullable enum parameter is the number behind it.
    private static JsonNode? Name(Type declared, JsonValue value) =>
        ( Nullable.GetUnderlyingType(declared) ?? declared ) is { IsEnum: true } type && long.TryParse(value.ToJsonString(), out var number)
            ? JsonValue.Create(Enum.ToObject(type, number).ToString())
            : null;
}
