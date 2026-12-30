using System.Net;

using AspNetCore.Tests.Library;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;

using Rocket.Surgery.LaunchPad.AspNetCore.Joints;

namespace AspNetCore.Tests;

/// <summary>
///     An application without OpenAPI, wired by its joints: MVC finds the controller of a library that references
///     <c>Rocket.Surgery.LaunchPad.AspNetCore</c>, and the application takes uploads and answers with files and streams.
/// </summary>
[NotInParallel(nameof(SystemJsonTextJoint.KeepReflectionSwitch))]
public class LibraryControllerTests
{
    private static readonly byte[] Bytes = [1, 2, 3];

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    // Neither the packages under test nor what they depend on bring it, which is why this project proves the rest.
    [Test]
    public async Task Should_Not_Have_OpenApi()
    {
        var dependencies = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "AspNetCore.Tests.deps.json"), Cancellation);

        await dependencies.Should().Contain("Rocket.Surgery.LaunchPad.AspNetCore.Mvc/");
        await dependencies.Should().NotContain("OpenApi");
    }

    [Test]
    public async Task Should_Serve_The_Controller_Of_A_Library()
    {
        await using var app = await Start();
        using var client = app.GetTestClient();

        await ( await client.GetStringAsync(new Uri("/cargo/Document", UriKind.Relative), Cancellation) ).Should().BeEqualTo("cargo");
    }

    [Test]
    [Arguments(nameof(CargoController.Upload), "the file")]
    [Arguments(nameof(CargoController.UploadForm), "Falcon: file.txt")]
    [Arguments("minimal", "file.txt")]
    public async Task Should_Take_An_Upload(string action, string expected)
    {
        await using var app = await Start();
        using var client = app.GetTestClient();
        using var form = new MultipartFormDataContent { { new StringContent("the file"), "file", "file.txt" }, { new StringContent("Falcon"), "title" } };

        using var response = await client.PostAsync(new Uri($"/cargo/{action}", UriKind.Relative), form, Cancellation);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await ( await response.Content.ReadAsStringAsync(Cancellation) ).Should().BeEqualTo(expected);
    }

    [Test]
    [Arguments(nameof(CargoController.ReturnStream))]
    [Arguments(nameof(CargoController.ReturnFile))]
    [Arguments(nameof(CargoController.ReturnFileStream))]
    [Arguments("minimal-file")]
    [Arguments("minimal-stream")]
    public async Task Should_Answer_With_A_File(string action)
    {
        await using var app = await Start();
        using var client = app.GetTestClient();

        await ( await client.GetByteArrayAsync(new Uri($"/cargo/{action}", UriKind.Relative), Cancellation) ).Should().BeEquivalentTo(Bytes, CollectionOrdering.Matching);
    }

    private static async Task<WebApplication> Start()
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { ApplicationName = typeof(LibraryControllerTests).Assembly.GetName().Name });
        builder.WebHost.UseTestServer();
        var app = await builder.ConfigureDovetail(Cancellation);
        app.MapControllers();
        app.MapPost("/cargo/minimal", (IFormFile file) => file.FileName).DisableAntiforgery();
        app.MapGet("/cargo/minimal-file", () => TypedResults.File(Bytes, "image/png"));
        app.MapGet("/cargo/minimal-stream", () => TypedResults.Stream(new MemoryStream(Bytes), "image/png"));
        await app.StartAsync(Cancellation);
        return app;
    }
}
