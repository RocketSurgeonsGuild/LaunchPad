using System.Buffers;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;

namespace Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks;

/// <summary>
///     Writes a <see cref="HealthReport" /> as JSON in the shape the HealthChecks.UI dashboard reads (<c>UIResponseWriter</c>).
/// </summary>
/// <remarks>
///     <para>
///         The report is written with a <see cref="Utf8JsonWriter" />, never through reflection, so the writer is trim and native AOT safe
///         (ADR 0007). Each health check data value is written with the metadata the application's HTTP JSON options resolve for it
///         (<c>ConfigureHttpJsonOptions</c>, or a resolver added with <c>AddJsonTypeInfoResolver</c>); a value no resolver knows is written as its
///         <see cref="object.ToString" />.
///     </para>
///     <para>
///         The <c>exception</c> of an entry is the whole <see cref="Exception.ToString" />: its type, message, stack trace and inner exceptions.
///         The report has it only in Development, on the health port (<see cref="LaunchPadHealthCheckOptions.Port" />), or where
///         <see cref="LaunchPadHealthCheckOptions.IncludeExceptions" /> says so. Elsewhere it has nothing taken from an exception.
///     </para>
/// </remarks>
/// <example>
///     <code language="json">
///     {
///       "status": "Healthy",
///       "totalDuration": "00:00:00.0012345",
///       "entries": {
///         "db": { "data": {}, "description": "fine", "duration": "00:00:00.0010000", "status": "Healthy", "tags": ["ready"] }
///       }
///     }
///     </code>
/// </example>
[PublicAPI]
public static class LaunchPadHealthCheckResponseWriter
{
    /// <summary>The content type the report is written with.</summary>
    public const string ContentType = "application/json; charset=utf-8";

    /// <summary>
    ///     Writes the report to the response. Use it as a <c>HealthCheckOptions.ResponseWriter</c>.
    /// </summary>
    /// <param name="context">The context of the request.</param>
    /// <param name="report">The report to write.</param>
    public static async Task WriteAsync(HttpContext context, HealthReport report)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(report);

        context.Response.ContentType = ContentType;
        var serializerOptions = context.RequestServices?.GetService<IOptions<HttpJsonOptions>>()?.Value.SerializerOptions;

        // The serializer flushes the writer after each value of the data, which a response doesn't allow: the report is written apart first.
        var json = new ArrayBufferWriter<byte>();
        await using (var writer = new Utf8JsonWriter(json))
        {
            Write(writer, report, serializerOptions, IncludesExceptions(context));
        }

        await context.Response.Body.WriteAsync(json.WrittenMemory, context.RequestAborted);
    }

    /// <summary>
    ///     Writes the report as a JSON object.
    /// </summary>
    /// <param name="writer">The writer to write to.</param>
    /// <param name="report">The report to write.</param>
    /// <param name="serializerOptions">The options whose resolvers write the health check data values, if any.</param>
    /// <param name="includeExceptions">Whether the report has the exceptions of the failed checks.</param>
    public static void Write(Utf8JsonWriter writer, HealthReport report, JsonSerializerOptions? serializerOptions = null, bool includeExceptions = false)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(report);

        writer.WriteStartObject();
        writer.WriteString("status", report.Status.ToString());
        writer.WriteString("totalDuration", report.TotalDuration.ToString());
        writer.WriteStartObject("entries");
        foreach (var (name, entry) in report.Entries)
        {
            writer.WriteStartObject(name);

            writer.WriteStartObject("data");
            foreach (var (key, value) in entry.Data)
            {
                if (!includeExceptions && ( value is Exception || ( value is string text && Quotes(text, entry.Exception) ) )) continue;
                writer.WritePropertyName(key);
                WriteValue(writer, value, serializerOptions);
            }

            writer.WriteEndObject();

            if (Description(entry, includeExceptions) is { } description) writer.WriteString("description", description);
            writer.WriteString("duration", entry.Duration.ToString());
            if (includeExceptions && entry.Exception is { } exception) writer.WriteString("exception", exception.ToString());
            writer.WriteString("status", entry.Status.ToString());

            writer.WriteStartArray("tags");
            foreach (var tag in entry.Tags)
            {
                writer.WriteStringValue(tag);
            }

            writer.WriteEndArray();

            writer.WriteEndObject();
        }

        writer.WriteEndObject();
        writer.WriteEndObject();
    }

    // As HealthChecks.UI does, an entry with no description of its own is described by its exception's message. ASP.NET Core describes a check
    // that threw that way itself, and a check may quote the message in a sentence of its own.
    private static string? Description(HealthReportEntry entry, bool includeExceptions) =>
        includeExceptions
            ? entry.Description ?? entry.Exception?.Message
            : Quotes(entry.Description, entry.Exception)
                ? null
                : entry.Description;

    // Whether a text has the message of the exception or of one inside it.
    private static bool Quotes(string? text, Exception? exception) =>
        text is { }
     && exception is { }
     && ( ( exception.Message is { Length: > 0 } message && text.Contains(message, StringComparison.Ordinal) )
       || ( exception is AggregateException { InnerExceptions: var all } ? all.Any(inner => Quotes(text, inner)) : Quotes(text, exception.InnerException) ) );

    private static bool IncludesExceptions(HttpContext context)
    {
        if (context.RequestServices is not { } services) return false;
        var options = services.GetService<IOptions<LaunchPadHealthCheckOptions>>()?.Value;
        return options?.IncludeExceptions ?? ( services.GetService<IHostEnvironment>()?.IsDevelopment() is true || IsOnHealthPort(context, services, options?.Port) );
    }

    // The port counts only where the server listens on it: elsewhere the report is on the application's own addresses.
    private static bool IsOnHealthPort(HttpContext context, IServiceProvider services, int? port) =>
        port is { } own
     && context.Connection.LocalPort == own
     && services.GetService<IServer>() is { } server
     && HealthCheckPortStartupFilter.IsBound(server.Features, own);

    private static void WriteValue(Utf8JsonWriter writer, object? value, JsonSerializerOptions? options)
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

        // Apart first: a value that can't be written, such as a NaN, must not take the report with it.
        if (TryGetTypeInfo(options, value.GetType()) is { } typeInfo && TrySerialize(value, typeInfo) is { } json) writer.WriteRawValue(json);
        else writer.WriteStringValue(value.ToString());
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "A converter or a member of the value can throw anything")]
    private static byte[]? TrySerialize(object value, JsonTypeInfo typeInfo)
    {
        try
        {
            return JsonSerializer.SerializeToUtf8Bytes(value, typeInfo);
        }
        catch (Exception)
        {
            return null;
        }
    }

    // The type info is resolved before anything is written, so a type no resolver supports falls back without leaving a half written value.
    private static JsonTypeInfo? TryGetTypeInfo(JsonSerializerOptions? options, Type type)
    {
        if (options is null) return null;
        try
        {
            return options.TryGetTypeInfo(type, out var typeInfo) ? typeInfo : null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }
}
