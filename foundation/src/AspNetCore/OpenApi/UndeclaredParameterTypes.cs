using System.Collections;
using System.Collections.Frozen;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Rocket.Surgery.LaunchPad.AspNetCore.OpenApi;

/// <summary>
///     The metadata of the types that take the place of an <see cref="UndeclaredParameter" />'s own, <see cref="IComparable" /> for most values and
///     <see cref="Array" /> for a collection. It says nothing of the type, and only writes the parameter's default value, which ASP.NET Core puts in
///     the document through it: a default value has to be of the type, which is why they are not types of LaunchPad's own.
/// </summary>
/// <remarks>
///     System.Text.Json writes a value held as an <see cref="object" /> with the metadata of its nearest base type, so with this metadata it would
///     write every enum and every array. Only the options ASP.NET Core describes documents with may: they wrap the resolvers of the HTTP JSON
///     options, while those options, and a copy of them such as SignalR's, have this resolver in their own chain and get nothing from it. Other
///     options that wrap those resolvers do get the metadata, which writes nothing before a document has named the schema of its type.
/// </remarks>
internal sealed class UndeclaredParameterTypes : IJsonTypeInfoResolver
{
    // The first one a parameter's type is assignable to and the application's contexts don't declare is taken: what a context says of
    // IComparable stays, and is not about the parameter.
    private static readonly Type[] Values = [typeof(IComparable), typeof(ValueType), typeof(IFormattable), typeof(IConvertible)];
    private static readonly Type[] Collections = [typeof(Array), typeof(IList), typeof(ICollection), typeof(IEnumerable)];

    private static readonly FrozenDictionary<Type, Func<JsonSerializerOptions, JsonTypeInfo>> Metadata = new Dictionary<Type, Func<JsonSerializerOptions, JsonTypeInfo>>
    {
        [typeof(IComparable)] = Create<IComparable>,
        [typeof(ValueType)] = Create<ValueType>,
        [typeof(IFormattable)] = Create<IFormattable>,
        [typeof(IConvertible)] = Create<IConvertible>,
        [typeof(Array)] = Create<Array>,
        [typeof(IList)] = Create<IList>,
        [typeof(ICollection)] = Create<ICollection>,
        [typeof(IEnumerable)] = Create<IEnumerable>,
    }.ToFrozenDictionary();

    /// <summary>The type that takes the place of a parameter's.</summary>
    /// <param name="type">The type the endpoint declares.</param>
    /// <param name="isDeclared">Whether a JSON context declares a type.</param>
    public static Type For(Type type, Func<Type, bool> isDeclared)
    {
        var value = Nullable.GetUnderlyingType(type) ?? type;
        var free = ( value != typeof(string) && typeof(IEnumerable).IsAssignableFrom(value) ? Collections : Values ).Where(z => !isDeclared(z)).ToArray();
        // Without a base type of its own, a parameter has no other default value than null.
        return free.FirstOrDefault(z => z.IsAssignableFrom(value)) ?? free.FirstOrDefault() ?? typeof(object);
    }

    /// <summary>Whether the metadata is that of a type that took the place of a parameter's.</summary>
    public static bool Has(JsonTypeInfo typeInfo) => typeInfo.Converter is IDefaultValueConverter;

    /// <summary>Whether the metadata is that of a type that took the place of a parameter's, which may write its default value from now on.</summary>
    public static bool Describe(JsonTypeInfo typeInfo) => typeInfo.Converter is IDefaultValueConverter converter && ( converter.IsOfDocument = true );

    public JsonTypeInfo? GetTypeInfo(Type type, JsonSerializerOptions options) =>
        Metadata.TryGetValue(type, out var create) && !options.TypeInfoResolverChain.Contains(this) ? create(options) : null;

    private static JsonTypeInfo Create<T>(JsonSerializerOptions options) => JsonMetadataServices.CreateValueInfo<T>(options, new DefaultValueConverter<T>());

    private interface IDefaultValueConverter
    {
        bool IsOfDocument { set; }
    }

    private sealed class DefaultValueConverter<T> : JsonConverter<T>, IDefaultValueConverter
    {
        private volatile bool _isOfDocument;

        public bool IsOfDocument { set => _isOfDocument = value; }

        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => throw NotJson(typeToConvert);

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            if (!_isOfDocument) throw NotJson(value?.GetType() ?? typeof(T));
            WriteValue(writer, value);
        }

        private static NotSupportedException NotJson(Type type) =>
            new($"No JSON context declares {type}. {typeof(T)} stands for the type of a parameter in an OpenAPI document and is never JSON.");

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
                // The document would round a larger one, and takes a number as text too.
                case sbyte or byte or short or ushort or int or uint or long or <= (ulong)long.MaxValue or decimal:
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
