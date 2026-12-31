using System.Text.Json;

using Grpc.Core;
using Grpc.Core.Interceptors;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.Grpc;

/// <summary>
///     A shared interceptor for handling problem details exceptions
/// </summary>
/// <typeparam name="T"></typeparam>
/// <remarks>
///     Create the interceptor with its status code
/// </remarks>
/// <param name="statusCode"></param>
/// <param name="options">
///     The JSON options the problem details properties are written with. Their resolver chain must know the property types: the built in
///     interceptors use the ASP.NET Core HTTP JSON options, which LaunchPad's <c>SystemTextJsonJoint</c> fills from the registered resolvers.
/// </param>
[PublicAPI]
public abstract class ProblemDetailsInterceptor<T>(StatusCode statusCode, JsonSerializerOptions options) : Interceptor
    where T : Exception, IProblemDetailsData
{
    /// <summary>
    ///     The trailer that has what the exception says about the problem, as UTF-8 JSON.
    /// </summary>
    internal const string DetailsTrailer = "problem-details-bin";

    private const string CaseTrailer = "case";

    /// <inheritdoc />
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation
    )
    {
        try
        {
            return await continuation(request, context);
        }
        catch (T exception)
        {
            throw CreateException(exception, _options);
        }
    }

    /// <inheritdoc />
    /// <remarks>
    ///     A stream has no response to answer with, so a stream request reports a failure by throwing, when its first item is asked for.
    /// </remarks>
    public override async Task ServerStreamingServerHandler<TRequest, TResponse>(
        TRequest request,
        IServerStreamWriter<TResponse> responseStream,
        ServerCallContext context,
        ServerStreamingServerMethod<TRequest, TResponse> continuation
    )
    {
        try
        {
            await continuation(request, responseStream, context);
        }
        catch (T exception)
        {
            throw CreateException(exception, _options);
        }
    }

    /// <summary>
    ///     Allows customizing the metadata before it is returned to the rpc system
    /// </summary>
    /// <param name="metadata"></param>
    /// <returns></returns>
    protected virtual Metadata CustomizeMetadata(Metadata metadata) => metadata;

    private static Metadata CreateMetadata(T exception, JsonSerializerOptions options)
    {
        var metadata = new Metadata { { DetailsTrailer, Serialize(exception, options) } };
        // the generated services send the name of a union response's case as text
        if (exception.Properties.TryGetValue(CaseTrailer, out var value) && value is string { Length: > 0 } name && !name.AsSpan().ContainsAnyExceptInRange(' ', '~'))
            metadata.Add(CaseTrailer, name);
        return metadata;
    }

    private static byte[] Serialize(T exception, JsonSerializerOptions options)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            if (exception.Link is { } link) writer.WriteString("type", link);
            if (exception.Title is { } title) writer.WriteString("title", title);
            writer.WriteString("detail", exception.Message);
            if (exception.Instance is { } instance) writer.WriteString("instance", instance);
            if (exception.Properties.Count > 0)
            {
                writer.WriteStartObject("properties");
                foreach (var (name, value) in exception.Properties)
                {
                    writer.WritePropertyName(name);
                    WriteValue(writer, value, options);
                }

                writer.WriteEndObject();
            }

            writer.WriteEndObject();
        }

        return stream.ToArray();
    }

    // Written with the metadata the options' resolver chain has for the value's type, so no reflection is needed. A value that can't be
    // written, because no resolver knows its type or one inside it, is sent as its ToString(): it must not replace the error. It is
    // serialized apart first, so that nothing half written stays.
    private static void WriteValue(Utf8JsonWriter writer, object? value, JsonSerializerOptions options)
    {
        switch (value)
        {
            case null:
                writer.WriteNullValue();
                return;
            case string text:
                writer.WriteStringValue(text);
                return;
            default:
                break;
        }

        if (TrySerialize(value, options) is { } json) writer.WriteRawValue(json);
        else writer.WriteStringValue(value.ToString());
    }

    // A NaN has no JSON, and a converter or a member of the value can throw anything.
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Whatever the value throws, the client gets the exception it is a property of")]
    private static byte[]? TrySerialize(object value, JsonSerializerOptions options)
    {
        try
        {
            return options.TryGetTypeInfo(value.GetType(), out var typeInfo) ? JsonSerializer.SerializeToUtf8Bytes(value, typeInfo) : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private RpcException CreateException(T exception, JsonSerializerOptions options) => new(
        new(_statusCode, exception.Title ?? exception.Message, exception),
        CustomizeMetadata(CreateMetadata(exception, options)),
        exception.Message
    );

    private readonly StatusCode _statusCode = statusCode;
    private readonly JsonSerializerOptions _options = options;
}
