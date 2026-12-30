using Hosting.Tests.Scaffolding;

namespace Hosting.Tests;

/// <summary>
///     The API versioning joint of <c>Rocket.Surgery.LaunchPad.Hosting</c>, written into an ASP.NET Core application that references
///     Asp.Versioning. It turns on the reporting of versions, so a versioned endpoint answers with the <c>api-supported-versions</c> and
///     <c>api-deprecated-versions</c> headers, and with the <c>Sunset</c> header of a sunset policy the application declares.
/// </summary>
public class ApiVersioningTemplateTests
{
    private const string ApiVersioningJoint = "LaunchPadApiVersioningJoint";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Report_Supported_And_Deprecated_Versions_And_The_Sunset_Policy()
    {
        var package = await PackedHosting.Pack();
        using var tree = ThrowawayTree.OutsideTheRepository(package);
        tree.AddProject("app", Application(package).WithProgram(VersionedProgram));

        await tree.Build("app", Cancellation);
        var output = await tree.Run("app", Cancellation);

        await tree.EmittedTemplates("app").Should().Contain(ApiVersioningJoint);
        // The application's own log lines come first: only the headers it writes are read.
        var headers = output.ReplaceLineEndings("\n").Split('\n').Where(line => line.StartsWith("api-", StringComparison.Ordinal) || line.StartsWith("Sunset:", StringComparison.Ordinal));
        await headers.Should().BeEquivalentTo(["api-supported-versions:1.0, 2.0", "api-deprecated-versions:0.9", "Sunset:Tue, 01 Jan 2030 00:00:00 GMT"]);
    }

    /// <summary>
    ///     The generic host has no HTTP endpoints to report versions on, and an application that doesn't reference Asp.Versioning has no
    ///     options to set: neither gets the joint.
    /// </summary>
    [Test]
    public async Task Should_Not_Give_An_Application_Without_Asp_Versioning_Or_Http_The_Joint()
    {
        var package = await PackedHosting.Pack();
        using var tree = ThrowawayTree.OutsideTheRepository(package);
        tree.AddProject("web", AppProject.Standalone(HostModel.AspNetCore).AddPackage(package.PackageId, package.Version));
        tree.AddProject(
            "worker",
            AppProject.Standalone(HostModel.GenericHost).AddPackage(package.PackageId, package.Version).AddPackage(AspVersioningHttp)
        );

        await tree.Build("web", Cancellation);
        await tree.Build("worker", Cancellation);

        await tree.EmittedTemplates("web").Should().NotContain(ApiVersioningJoint);
        await tree.EmittedTemplates("worker").Should().NotContain(ApiVersioningJoint);
    }

    /// <summary>The text that lands in the application.</summary>
    [Test]
    public async Task Should_Write_The_ApiVersioning_Joint_As_An_Internal_Embedded_Application_Joint()
    {
        var package = await PackedHosting.Pack();
        using var tree = ThrowawayTree.OutsideTheRepository(package);
        tree.AddProject("app", Application(package));

        await tree.Build("app", Cancellation);

        await Verify(tree.EmittedTemplate("app", ApiVersioningJoint), "cs");
    }

    private const string AspVersioningHttp = "Asp.Versioning.Http";

    private static AppProject Application(PackedHosting package) =>
        AppProject.Standalone(HostModel.AspNetCore).AddPackage(package.PackageId, package.Version).AddPackage(AspVersioningHttp);

    /// <summary>
    ///     A versioned Minimal API endpoint with a deprecated version and a sunset policy for 1.0, which the application declares itself.
    ///     The program asks for version 1.0 and writes the headers the answer carries.
    /// </summary>
    private const string VersionedProgram = """
        using System;
        using System.Linq;
        using System.Net.Http;
        using Asp.Versioning;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.AspNetCore.Hosting;
        using Microsoft.AspNetCore.Http;
        using Microsoft.Extensions.DependencyInjection;
        using Throwaway;

        var builder = WebApplication.CreateBuilder(args);
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddApiVersioning(options => options.Policies.Sunset(1.0).Effective(new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero)));
        await using var app = await builder.ConfigureDovetail();
        var versions = app.NewApiVersionSet().HasApiVersion(new ApiVersion(1, 0)).HasApiVersion(new ApiVersion(2, 0)).HasDeprecatedApiVersion(new ApiVersion(0, 9)).Build();
        app.MapGet("/rockets", () => "rockets").WithApiVersionSet(versions);
        await app.StartAsync();

        using var http = new HttpClient();
        using var response = await http.GetAsync(app.Urls.First() + "/rockets?api-version=1.0");
        foreach (var name in new[] { "api-supported-versions", "api-deprecated-versions", "Sunset" })
        {
            Console.WriteLine($"{name}:{(response.Headers.TryGetValues(name, out var values) ? string.Join(", ", values) : "")}");
        }

        await app.StopAsync();
        """;
}
