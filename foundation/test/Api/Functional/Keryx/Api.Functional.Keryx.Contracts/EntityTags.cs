using System.Runtime.Serialization;
using Keryx;
using Rocket.Surgery.LaunchPad.Api;
namespace Api.Functional.Keryx.Contracts;

// Entity tag members of the types a handler keeps, served only by the Launches* Minimal API and controller hosts. Each operation answers with
// the entity tag it read from If-Match, so a test sees both directions: the header parsed into the member, and the member formatted as ETag.

/// <summary>
///     A version kept as a strong ID, written out as the Primitives generator writes a <c>[StrongId&lt;Guid&gt;]</c>: parsable and formattable.
///     The API generators see a domain primitive of a referenced assembly by those interfaces only.
/// </summary>
[System.Text.Json.Serialization.JsonConverter(typeof(RevisionIdJsonConverter))]
public readonly record struct RevisionId(Guid Value) : ISpanParsable<RevisionId>, ISpanFormattable
{
    public static RevisionId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s, provider));

    public static bool TryParse(string? s, IFormatProvider? provider, out RevisionId result)
    {
        var parsed = Guid.TryParse(s, provider, out var value);
        result = new(value);
        return parsed;
    }

    public static RevisionId Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => new(Guid.Parse(s, provider));

    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out RevisionId result)
    {
        var parsed = Guid.TryParse(s, provider, out var value);
        result = new(value);
        return parsed;
    }

    public string ToString(string? format, IFormatProvider? formatProvider) => Value.ToString(format, formatProvider);

    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider) =>
        ( (ISpanFormattable)Value ).TryFormat(destination, out charsWritten, format, provider);
}

/// <summary>A <see cref="RevisionId" /> as its <see cref="Guid" /> in JSON.</summary>
public sealed class RevisionIdJsonConverter : System.Text.Json.Serialization.JsonConverter<RevisionId>
{
    public override RevisionId Read(ref System.Text.Json.Utf8JsonReader reader, Type typeToConvert, System.Text.Json.JsonSerializerOptions options) => new(reader.GetGuid());

    public override void Write(System.Text.Json.Utf8JsonWriter writer, RevisionId value, System.Text.Json.JsonSerializerOptions options) => writer.WriteStringValue(value.Value);
}

[DataContract] public sealed record CountedTag([property: DataMember(Order = 1), ETag] int? Version);

[DataContract] public sealed record StampedTag([property: DataMember(Order = 1), ETag] long? Version);

[DataContract] public sealed record KeyedTag([property: DataMember(Order = 1), ETag] Guid? Version);

[DataContract] public sealed record DatedTag([property: DataMember(Order = 1), ETag] DateTimeOffset? Version);

[DataContract] public sealed record RowTag([property: DataMember(Order = 1), ETag] byte[]? Version);

[DataContract] public sealed record RevisionTag([property: DataMember(Order = 1), ETag] RevisionId? Version);

public static partial class EchoCountedTag
{
    [DataContract] public sealed record Request([property: DataMember(Order = 1), IfMatch] int? Version) : IRequest<CountedTag>;

    public sealed partial class Handler
    {
        private ValueTask<CountedTag> Handle(Request request, CancellationToken cancellationToken) => new(new CountedTag(request.Version));
    }
}

public static partial class EchoStampedTag
{
    [DataContract] public sealed record Request([property: DataMember(Order = 1), IfMatch] long? Version) : IRequest<StampedTag>;

    public sealed partial class Handler
    {
        private ValueTask<StampedTag> Handle(Request request, CancellationToken cancellationToken) => new(new StampedTag(request.Version));
    }
}

public static partial class EchoKeyedTag
{
    [DataContract] public sealed record Request([property: DataMember(Order = 1), IfMatch] Guid? Version) : IRequest<KeyedTag>;

    public sealed partial class Handler
    {
        private ValueTask<KeyedTag> Handle(Request request, CancellationToken cancellationToken) => new(new KeyedTag(request.Version));
    }
}

public static partial class EchoDatedTag
{
    [DataContract] public sealed record Request([property: DataMember(Order = 1), IfMatch] DateTimeOffset? Version) : IRequest<DatedTag>;

    public sealed partial class Handler
    {
        private ValueTask<DatedTag> Handle(Request request, CancellationToken cancellationToken) => new(new DatedTag(request.Version));
    }
}

public static partial class EchoRowTag
{
    [DataContract] public sealed record Request([property: DataMember(Order = 1), IfMatch] byte[]? Version) : IRequest<RowTag>;

    public sealed partial class Handler
    {
        private ValueTask<RowTag> Handle(Request request, CancellationToken cancellationToken) => new(new RowTag(request.Version));
    }
}

public static partial class EchoRevisionTag
{
    [DataContract] public sealed record Request([property: DataMember(Order = 1), IfMatch] RevisionId? Version) : IRequest<RevisionTag>;

    public sealed partial class Handler
    {
        private ValueTask<RevisionTag> Handle(Request request, CancellationToken cancellationToken) => new(new RevisionTag(request.Version));
    }
}

// An [IfMatch] member that isn't nullable makes the header required: without it, or with *, the HTTP servers answer 428 before the handler runs.
// EditRequiredTextTag has a body too: MVC would validate its non-nullable string as required before the header is applied, and the generated
// controller keeps it out of that validation.

[DataContract] public sealed record TextTag([property: DataMember(Order = 1), ETag] string? Version);

public static partial class EchoRequiredCountedTag
{
    [DataContract] public sealed record Request([property: DataMember(Order = 1), IfMatch] int Version) : IRequest<CountedTag>;

    public sealed partial class Handler
    {
        private ValueTask<CountedTag> Handle(Request request, CancellationToken cancellationToken) => new(new CountedTag(request.Version));
    }
}

public static partial class EchoRequiredTextTag
{
    [DataContract] public sealed record Request([property: DataMember(Order = 1), IfMatch] string Version) : IRequest<TextTag>;

    public sealed partial class Handler
    {
        private ValueTask<TextTag> Handle(Request request, CancellationToken cancellationToken) => new(new TextTag(request.Version));
    }
}

public static partial class EditRequiredTextTag
{
    [DataContract]
    public sealed record Request([property: DataMember(Order = 1)] string Name) : IRequest<TextTag>
    {
        [DataMember(Order = 2), IfMatch]
        public string Version { get; init; } = null!;
    }

    public sealed partial class Handler
    {
        private ValueTask<TextTag> Handle(Request request, CancellationToken cancellationToken) => new(new TextTag(request.Version));
    }
}

// An [IfMatch] member that is a list has every entity tag of the header. The answers repeat them, since a response has only one of its own.

[DataContract] public sealed record ListedTags([property: DataMember(Order = 1)] IReadOnlyList<string> Versions);

public static partial class EchoListedCountedTags
{
    [DataContract] public sealed record Request([property: DataMember(Order = 1), IfMatch] long[]? Versions) : IRequest<ListedTags>;

    public sealed partial class Handler
    {
        private ValueTask<ListedTags> Handle(Request request, CancellationToken cancellationToken) =>
            new(new ListedTags([.. ( request.Versions ?? [] ).Select(z => z.ToString(System.Globalization.CultureInfo.InvariantCulture))]));
    }
}

public static partial class EchoListedRowTags
{
    [DataContract] public sealed record Request([property: DataMember(Order = 1), IfMatch] IReadOnlyList<byte[]> Versions) : IRequest<ListedTags>;

    public sealed partial class Handler
    {
        private ValueTask<ListedTags> Handle(Request request, CancellationToken cancellationToken) => new(new ListedTags([.. request.Versions.Select(Convert.ToBase64String)]));
    }
}
