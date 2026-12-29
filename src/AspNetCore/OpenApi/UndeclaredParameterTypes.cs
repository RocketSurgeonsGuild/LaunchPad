using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Rocket.Surgery.LaunchPad.AspNetCore.OpenApi;

/// <summary>
///     The metadata of the types that take the place of an <see cref="UndeclaredParameter" />'s own: <see cref="IComparable" /> for a value and
///     <see cref="Array" /> for a collection. It says nothing of the type, and only writes the parameter's default value, which ASP.NET Core puts in
///     the document through it: a default value has to be of the type, which is why they are not types of LaunchPad's own.
/// </summary>
/// <param name="http">The HTTP JSON options, which the metadata is not for: only the copy of them ASP.NET Core describes documents with has it.</param>
internal sealed class UndeclaredParameterTypes(JsonSerializerOptions http) : IJsonTypeInfoResolver
{
    /// <summary>The type that takes the place of a parameter's.</summary>
    public static Type For(Type type) => type.IsArray || ( type != typeof(string) && typeof(System.Collections.IEnumerable).IsAssignableFrom(type) ) ? typeof(Array) : typeof(IComparable);

    /// <summary>Whether the metadata is that of a type that took the place of a parameter's.</summary>
    public static bool Has(JsonTypeInfo typeInfo) => typeInfo.Converter is IDefaultValueConverter;

    public JsonTypeInfo? GetTypeInfo(Type type, JsonSerializerOptions options) =>
        ReferenceEquals(options, http) ? null
        : type == typeof(IComparable) ? JsonMetadataServices.CreateValueInfo<IComparable>(options, new DefaultValueConverter<IComparable>())
        : type == typeof(Array) ? JsonMetadataServices.CreateValueInfo<Array>(options, new DefaultValueConverter<Array>())
        : null;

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
