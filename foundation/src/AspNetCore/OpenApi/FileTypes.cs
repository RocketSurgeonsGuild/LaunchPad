using System.Collections.Frozen;
using System.IO.Pipelines;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Rocket.Surgery.LaunchPad.AspNetCore.OpenApi;

/// <summary>
///     The types of an upload or a file: what an endpoint takes from a form, or reads or writes as it is. None of them is ever JSON, but ASP.NET
///     Core asks the HTTP JSON options for their metadata to describe them in an OpenAPI document, and one type without metadata makes the whole
///     document answer 500.
/// </summary>
/// <remarks>
///     The metadata says that a converter handles the type and nothing of its members, so it needs neither reflection nor a JSON context, which
///     would describe <see cref="Stream.Length" /> and the like. The converter only throws: it is there for the document, not for the wire.
///     <c>LPAD1055</c> has the same list (<c>ControllerActionTypes</c> in <c>foundation/src/Analyzers</c>): a type added here is added there.
/// </remarks>
internal sealed class FileTypes : IJsonTypeInfoResolver
{
    private static readonly FrozenDictionary<Type, Func<JsonSerializerOptions, JsonTypeInfo>> Factories =
        new Dictionary<Type, Func<JsonSerializerOptions, JsonTypeInfo>>
        {
            [typeof(IFormFile)] = Create<IFormFile>,
            [typeof(IFormFileCollection)] = Create<IFormFileCollection>,
            [typeof(IFormCollection)] = Create<IFormCollection>,
            [typeof(Stream)] = Create<Stream>,
            [typeof(MemoryStream)] = Create<MemoryStream>,
            [typeof(FileStream)] = Create<FileStream>,
            [typeof(PipeReader)] = Create<PipeReader>,
            [typeof(FileResult)] = Create<FileResult>,
            [typeof(FileContentResult)] = Create<FileContentResult>,
            [typeof(FileStreamResult)] = Create<FileStreamResult>,
            [typeof(PhysicalFileResult)] = Create<PhysicalFileResult>,
            [typeof(VirtualFileResult)] = Create<VirtualFileResult>,
            [typeof(FileContentHttpResult)] = Create<FileContentHttpResult>,
            [typeof(FileStreamHttpResult)] = Create<FileStreamHttpResult>,
            [typeof(PhysicalFileHttpResult)] = Create<PhysicalFileHttpResult>,
            [typeof(VirtualFileHttpResult)] = Create<VirtualFileHttpResult>,
            // The collections of files MVC binds, which a document describes as an array of files.
            [typeof(IFormFile[])] = static options => JsonMetadataServices.CreateArrayInfo<IFormFile>(options, new()),
            [typeof(List<IFormFile>)] = static options => JsonMetadataServices.CreateListInfo<List<IFormFile>, IFormFile>(options, new()),
            [typeof(IList<IFormFile>)] = static options => JsonMetadataServices.CreateIListInfo<IList<IFormFile>, IFormFile>(options, new()),
            [typeof(ICollection<IFormFile>)] = static options => JsonMetadataServices.CreateICollectionInfo<ICollection<IFormFile>, IFormFile>(options, new()),
            [typeof(IEnumerable<IFormFile>)] = static options => JsonMetadataServices.CreateIEnumerableInfo<IEnumerable<IFormFile>, IFormFile>(options, new()),
            [typeof(IReadOnlyList<IFormFile>)] = static options => JsonMetadataServices.CreateIEnumerableInfo<IReadOnlyList<IFormFile>, IFormFile>(options, new()),
            [typeof(IReadOnlyCollection<IFormFile>)] = static options => JsonMetadataServices.CreateIEnumerableInfo<IReadOnlyCollection<IFormFile>, IFormFile>(options, new()),
        }.ToFrozenDictionary();

    public static FileTypes Resolver { get; } = new();

    /// <summary>Whether a value of the type is the bytes of a file: a stream, a file result or an uploaded file.</summary>
    public static bool IsFile(Type type) =>
        typeof(Stream).IsAssignableFrom(type)
     || typeof(PipeReader).IsAssignableFrom(type)
     || typeof(FileResult).IsAssignableFrom(type)
     || typeof(IFormFile).IsAssignableFrom(type)
     || type == typeof(FileContentHttpResult)
     || type == typeof(FileStreamHttpResult)
     || type == typeof(PhysicalFileHttpResult)
     || type == typeof(VirtualFileHttpResult);

    /// <summary>Whether a form value of the type is one uploaded file or more.</summary>
    public static bool IsUpload(Type? type) => typeof(IFormFile).IsAssignableFrom(type) || typeof(IEnumerable<IFormFile>).IsAssignableFrom(type);

    public JsonTypeInfo? GetTypeInfo(Type type, JsonSerializerOptions options) => Factories.TryGetValue(type, out var create) ? create(options) : null;

    private static JsonTypeInfo Create<T>(JsonSerializerOptions options) => JsonMetadataServices.CreateValueInfo<T>(options, new NotJson<T>());

    private sealed class NotJson<T> : JsonConverter<T>
    {
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => throw NotSupported();

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => throw NotSupported();

        private static NotSupportedException NotSupported() =>
            new($"{typeof(T)} is an upload or a file, which is never read or written as JSON. A Minimal API endpoint answers with a file through TypedResults.File or TypedResults.Stream.");
    }
}
