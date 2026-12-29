using System.IO.Pipelines;
using System.Net;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.AspNetCore.Joints;
using Rocket.Surgery.LaunchPad.Foundation;

namespace AspNetCore.Tests.OpenApi;

/// <summary>
///     An application wired by its joints describes uploads, streams and files in its OpenAPI documents, though no JSON context declares them:
///     as binary strings, and not by the members of the .NET type.
/// </summary>
[NotInParallel(nameof(SystemJsonTextJoint.KeepReflectionSwitch))]
public partial class FileOpenApiTests
{
    private const string MinimalApi = "minimal";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    [Arguments(nameof(FilesController.UploadFile), "multipart/form-data {file: binary}")]
    [Arguments(nameof(FilesController.UploadOptionalFile), "multipart/form-data {file: binary}")]
    [Arguments(nameof(FilesController.UploadFileCollection), "multipart/form-data {files: [binary]}")]
    [Arguments(nameof(FilesController.UploadArray), "multipart/form-data {files: [binary]}")]
    [Arguments(nameof(FilesController.UploadList), "multipart/form-data {files: [binary]}")]
    [Arguments(nameof(FilesController.UploadIList), "multipart/form-data {files: [binary]}")]
    [Arguments(nameof(FilesController.UploadICollection), "multipart/form-data {files: [binary]}")]
    [Arguments(nameof(FilesController.UploadIEnumerable), "multipart/form-data {files: [binary]}")]
    [Arguments(nameof(FilesController.UploadIReadOnlyList), "multipart/form-data {files: [binary]}")]
    [Arguments(nameof(FilesController.UploadIReadOnlyCollection), "multipart/form-data {files: [binary]}")]
    [Arguments(nameof(FilesController.UploadWithTitle), "multipart/form-data {file: binary, title: string}")]
    [Arguments(nameof(FilesController.UploadForm), "multipart/form-data {Title: string, File: binary, Others: [binary]}")]
    [Arguments(nameof(FilesController.UploadConsumedForm), "multipart/form-data {Title: string, File: binary, Others: [binary]}")]
    [Arguments(nameof(FilesController.FormWithoutFile), "application/x-www-form-urlencoded {Title: string}")]
    [Arguments(nameof(FilesController.FormCollection), "multipart/form-data {form: object}")]
    public async Task Should_Describe_What_An_Action_Takes(string action, string body)
    {
        await using var app = await Start();

        await Content(await Operation(app, action), "requestBody").Should().BeEqualTo(body);
    }

    [Test]
    [Arguments(nameof(FilesController.ReturnStream), "application/json binary, text/json binary")]
    [Arguments(nameof(FilesController.ReturnStreamResult), "image/png binary")]
    [Arguments(nameof(FilesController.ReturnMemoryStream), "image/png binary")]
    // ASP.NET Core says nothing about a result that no attribute describes
    [Arguments(nameof(FilesController.ReturnFileResult), "")]
    [Arguments(nameof(FilesController.ReturnFileStreamResult), "")]
    [Arguments(nameof(FilesController.ReturnFileContentHttpResult), "")]
    [Arguments(nameof(FilesController.DeclareStream), "image/png binary")]
    [Arguments(nameof(FilesController.DeclareMemoryStream), "image/png binary")]
    [Arguments(nameof(FilesController.DeclareFileStream), "image/png binary")]
    [Arguments(nameof(FilesController.DeclarePipeReader), "image/png binary")]
    [Arguments(nameof(FilesController.DeclareFormFile), "image/png binary")]
    [Arguments(nameof(FilesController.DeclareFileResult), "image/png binary")]
    [Arguments(nameof(FilesController.DeclareFileContentResult), "image/png binary")]
    [Arguments(nameof(FilesController.DeclareFileStreamResult), "image/png binary")]
    [Arguments(nameof(FilesController.DeclarePhysicalFileResult), "image/png binary")]
    [Arguments(nameof(FilesController.DeclareVirtualFileResult), "image/png binary")]
    [Arguments(nameof(FilesController.DeclareFileContentHttpResult), "image/png binary")]
    [Arguments(nameof(FilesController.DeclareFileStreamHttpResult), "image/png binary")]
    [Arguments(nameof(FilesController.DeclarePhysicalFileHttpResult), "image/png binary")]
    [Arguments(nameof(FilesController.DeclareVirtualFileHttpResult), "image/png binary")]
    public async Task Should_Describe_What_An_Action_Answers(string action, string response)
    {
        await using var app = await Start();

        await Content(( await Operation(app, action) )["responses"]!, "200").Should().BeEqualTo(response);
    }

    public static IEnumerable<Func<(string Name, Delegate Handler, string Body)>> Uploads()
    {
        yield return () => ("IFormFile", (IFormFile file) => TypedResults.Ok(), "multipart/form-data {file: binary}");
        yield return () => ("IFormFileCollection", (IFormFileCollection files) => TypedResults.Ok(), "multipart/form-data {files: [binary]}");
        yield return () => ("IFormFile and a field", (IFormFile file, [FromForm] string title) => TypedResults.Ok(), "multipart/form-data {file: binary, title: string}");
        yield return () => ("IFormCollection", (IFormCollection form) => TypedResults.Ok(), "multipart/form-data object, application/x-www-form-urlencoded object");
        yield return () => ("Stream", (Stream body) => TypedResults.Ok(), "application/octet-stream binary");
        yield return () => ("PipeReader", (PipeReader body) => TypedResults.Ok(), "application/octet-stream binary");
    }

    [Test]
    [MethodDataSource(nameof(Uploads))]
    public async Task Should_Describe_What_A_Minimal_Api_Endpoint_Takes(string name, Delegate handler, string body)
    {
        await using var app = await Start(endpoints => endpoints.MapPost("/upload", handler));

        await Content(await Operation(app, MinimalApi), "requestBody").Should().BeEqualTo(body).Because(name);
    }

    [Test]
    [Arguments(typeof(Stream))]
    [Arguments(typeof(FileContentResult))]
    [Arguments(typeof(FileContentHttpResult))]
    [Arguments(typeof(FileStreamHttpResult))]
    [Arguments(typeof(PhysicalFileHttpResult))]
    [Arguments(typeof(VirtualFileHttpResult))]
    public async Task Should_Describe_What_A_Minimal_Api_Endpoint_Answers(Type type)
    {
        await using var app = await Start(endpoints => endpoints.MapGet("/file", () => Results.Bytes([1, 2, 3])).Produces(200, type, "image/png"));

        await Content(( await Operation(app, MinimalApi) )["responses"]!, "200").Should().BeEqualTo("image/png binary");
    }

    // A form class is the application's own type, so its own context has it, with its own metadata of IFormFile.
    [Test]
    public async Task Should_Describe_A_File_The_Context_Of_The_Application_Reaches()
    {
        await using var app = await Start(
            endpoints => endpoints.MapPost("/upload", ([FromForm] FilesController.Upload upload) => TypedResults.Ok()),
            builder => builder.Services.AddJsonTypeInfoResolver(UploadJsonContext.Default)
        );

        await Content(await Operation(app, MinimalApi), "requestBody")
             .Should()
             .BeEqualTo("multipart/form-data {title: string, file: binary, others: [binary]}, application/x-www-form-urlencoded {title: string, file: binary, others: [binary]}");
    }

    // The analyzer reports these (LPAD1055): LaunchPad has no metadata for every stream, result and collection there is.
    [Test]
    [Arguments(nameof(FilesController.UploadUnknownCollection), "HashSet`1[Microsoft.AspNetCore.Http.IFormFile]")]
    [Arguments(nameof(FilesController.ReturnUnknownStream), "System.IO.BufferedStream")]
    [Arguments(nameof(FilesController.DeclareUnknownResult), "Microsoft.AspNetCore.Mvc.JsonResult")]
    public async Task Should_Not_Describe_What_The_Analyzer_Reports(string action, string type)
    {
        await using var app = await Start();
        using var client = app.GetTestClient();

        using var response = await client.GetAsync(new Uri($"/openapi/{action}.json".ToLowerInvariant(), UriKind.Relative), Cancellation);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.InternalServerError);
        await JsonNode.Parse(await response.Content.ReadAsStringAsync(Cancellation))!["detail"]!.ToString().Should().Contain(type);
    }

    [Test]
    public async Task Should_Still_Take_And_Answer_Files()
    {
        await using var app = await Start(endpoints => endpoints.MapGet("/file", () => TypedResults.Stream(new MemoryStream([1, 2, 3]), "image/png")));
        using var client = app.GetTestClient();

        using var form = new MultipartFormDataContent { { new StringContent("the file"), "file", "file.txt" } };
        using var uploaded = await client.PostAsync(new Uri("/files/UploadFile", UriKind.Relative), form, Cancellation);

        await ( await uploaded.Content.ReadAsStringAsync(Cancellation) ).Should().BeEqualTo("the file");
        foreach (var path in new[] { "/files/ReturnStream", "/files/ReturnFileResult", "/file" })
        {
            await ( await client.GetByteArrayAsync(new Uri(path, UriKind.Relative), Cancellation) ).Should().BeEquivalentTo(new byte[] { 1, 2, 3 }, CollectionOrdering.Matching);
        }
    }

    // ASP.NET Core writes what a Minimal API handler returns as JSON, a stream too: that endpoint fails, and says what to do, but no other one.
    [Test]
    public async Task Should_Not_Write_A_Stream_As_Json()
    {
        await using var app = await Start(
            endpoints =>
            {
                endpoints.MapGet("/works", () => "it does");
                return endpoints.MapGet("/stream", Stream () => new MemoryStream([1, 2, 3]));
            }
        );
        using var client = app.GetTestClient();

        await ( await client.GetStringAsync(new Uri("/works", UriKind.Relative), Cancellation) ).Should().BeEqualTo("it does");
        using var response = await client.GetAsync(new Uri("/stream", UriKind.Relative), Cancellation);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.InternalServerError);
        await ( await response.Content.ReadAsStringAsync(Cancellation) ).Should().Contain("TypedResults.Stream");
    }

    private static async Task<WebApplication> Start(Func<IEndpointRouteBuilder, IEndpointConventionBuilder>? map = null, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateSlimBuilder(
            new WebApplicationOptions { EnvironmentName = "Development", ApplicationName = typeof(FileOpenApiTests).Assembly.GetName().Name }
        );
        builder.WebHost.UseTestServer();
        foreach (var document in typeof(FilesController).GetMethods().Select(z => z.GetCustomAttribute<FilesController.DocumentAttribute>()?.GroupName).OfType<string>().Append(MinimalApi))
        {
            builder.Services.AddOpenApi(document, options => options.ShouldInclude = description => description.GroupName == document);
        }

        configure?.Invoke(builder);
        var app = await builder.ConfigureDovetail(Cancellation);
        app.MapControllers();
        app.MapOpenApi();
        map?.Invoke(app).WithMetadata(new EndpointGroupNameAttribute(MinimalApi));
        await app.StartAsync(Cancellation);
        return app;
    }

    /// <summary>The one operation of a document, which matches the official schema, with every reference in it replaced by what it refers to.</summary>
    private static async Task<JsonNode> Operation(WebApplication app, string document)
    {
        using var client = app.GetTestClient();
        using var response = await client.GetAsync(new Uri($"/openapi/{document}.json".ToLowerInvariant(), UriKind.Relative), Cancellation);
        var json = await response.Content.ReadAsStringAsync(Cancellation);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK).Because(json);
        await OpenApiSchema.Errors(json).Should().BeEmpty();

        var root = JsonNode.Parse(json)!;
        return Resolve(root["paths"]!.AsObject().Single().Value!.AsObject().Single().Value!, root);
    }

    private static JsonNode Resolve(JsonNode node, JsonNode root) =>
        node switch
        {
            JsonObject value when value["$ref"] is { } reference => Resolve(root["components"]!["schemas"]![reference.ToString().Split('/')[^1]]!, root),
            JsonObject value => new JsonObject(value.Select(z => KeyValuePair.Create(z.Key, z.Value is { } child ? Resolve(child, root) : null))),
            JsonArray value => new JsonArray([.. value.Select(z => z is { } child ? Resolve(child, root) : null)]),
            _ => node.DeepClone(),
        };

    private static string Content(JsonNode parent, string name) =>
        string.Join(", ", ( parent[name]?["content"]?.AsObject() ?? [] ).Select(z => $"{z.Key} {Describe(z.Value!["schema"]!)}"));

    // A schema in short: a file is "binary", an array is in brackets and an object lists its properties.
    private static string Describe(JsonNode schema)
    {
        // null or the schema
        if (schema["oneOf"] is JsonArray either) return Describe(either.Single(z => z!["type"]?.ToString() != "null")!);
        var properties = ( schema["allOf"]?.AsArray() ?? [schema.DeepClone()] )
                        .SelectMany(z => z!["properties"]?.AsObject() ?? [])
                        .Select(z => $"{z.Key}: {Describe(z.Value!)}")
                        .ToArray();
        var type = schema["type"] is JsonArray types ? types.Select(z => z!.ToString()).Single(z => z != "null") : schema["type"]?.ToString();
        return properties.Length > 0 ? $"{{{string.Join(", ", properties)}}}"
            : type == "array" ? $"[{( schema["items"] is { } items ? Describe(items) : "" )}]"
            : schema["format"]?.ToString() ?? type ?? "anything";
    }

    [JsonSerializable(typeof(FilesController.Upload))]
    private sealed partial class UploadJsonContext : JsonSerializerContext;
}
