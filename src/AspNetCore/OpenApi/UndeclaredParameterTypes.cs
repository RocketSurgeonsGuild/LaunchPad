using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Rocket.Surgery.LaunchPad.AspNetCore.OpenApi;

/// <summary>
///     The metadata of the types that take the place of an <see cref="UndeclaredParameter" />'s own: <see cref="IComparable" /> for a value
///     (<see cref="ValueType" /> for a struct that isn't one) and <see cref="Array" /> for a collection. It says nothing of the type, and only
///     writes the parameter's default value, which ASP.NET Core puts in the document through it: a default value has to be of the type, which is
///     why they are not types of LaunchPad's own.
/// </summary>
/// <remarks>
///     System.Text.Json writes a value held as an <see cref="object" /> with the metadata of its nearest base type, so with this metadata it would
///     write every enum and every array. Only the options ASP.NET Core describes documents with have it: they wrap the resolvers of the HTTP JSON
///     options, while those options, and any copy of them such as SignalR's, have this resolver in their own chain.
/// </remarks>
internal sealed class UndeclaredParameterTypes : IJsonTypeInfoResolver
{
    /// <summary>The type that takes the place of a parameter's.</summary>
    public static Type For(Type type) =>
        type.IsArray || ( type != typeof(string) && typeof(System.Collections.IEnumerable).IsAssignableFrom(type) ) ? typeof(Array)
        : ( Nullable.GetUnderlyingType(type) ?? type ) is { IsValueType: true } value && !typeof(IComparable).IsAssignableFrom(value) ? typeof(ValueType)
        : typeof(IComparable);

    /// <summary>Whether the metadata is that of a type that took the place of a parameter's.</summary>
    public static bool Has(JsonTypeInfo typeInfo) => typeInfo.Converter is IDefaultValueConverter;

    public JsonTypeInfo? GetTypeInfo(Type type, JsonSerializerOptions options) =>
        type != typeof(IComparable) && type != typeof(ValueType) && type != typeof(Array) || options.TypeInfoResolverChain.Contains(this) ? null
        : type == typeof(IComparable) ? JsonMetadataServices.CreateValueInfo<IComparable>(options, new DefaultValueConverter<IComparable>())
        : type == typeof(ValueType) ? JsonMetadataServices.CreateValueInfo<ValueType>(options, new DefaultValueConverter<ValueType>())
        : JsonMetadataServices.CreateValueInfo<Array>(options, new DefaultValueConverter<Array>());

    private interface IDefaultValueConverter;

    private sealed class DefaultValueConverter<T> : JsonConverter<T>, IDefaultValueConverter
    {
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            throw new NotSupportedException($"{typeof(T)} stands for the type of a parameter in an OpenAPI document and is never read as JSON.");

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => WriteValue(writer, value);

        private static void WriteValue(Utf8JsonWriter writer, object? value)
        {
            switch (value)
            {
                case null:
                    writer.WriteNullValue();
                    break;
                case Array items:
                    writer.WriteStartArray();
                    foreach (var item in items) WriteValue(writer, item);
                    writer.WriteEndArray();
                    break;
                case bool boolean:
                    writer.WriteBooleanValue(boolean);
                    break;
                case sbyte or byte or short or ushort or int or uint or long or ulong or decimal:
                    writer.WriteNumberValue(Convert.ToDecimal(value, CultureInfo.InvariantCulture));
                    break;
                // An enum's name, among others.
                default:
                    writer.WriteStringValue(Convert.ToString(value, CultureInfo.InvariantCulture));
                    break;
            }
        }
    }
}
