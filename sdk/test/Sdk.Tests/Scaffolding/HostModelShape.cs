using Microsoft.Build.Utilities.ProjectCreation;

namespace Sdk.Tests.Scaffolding;

/// <summary>
///     What a throwaway project of each host model is made of. Each is declared the way an application declares itself, by its project SDK, its
///     output type and its references, and none declares a <c>DovetailHost</c>: finding the host model is the SDK's job.
/// </summary>
/// <param name="Sdk">The project SDK.</param>
/// <param name="OutputType">The output type, when the project SDK does not imply it.</param>
/// <param name="Packages">The packages an application of the host model references itself.</param>
internal sealed record HostModelShape(string Sdk, string? OutputType, IReadOnlyList<string> Packages)
{
    /// <summary>
    ///     The shape of a host model.
    /// </summary>
    /// <param name="host">The host model.</param>
    /// <returns>The shape.</returns>
    public static HostModelShape Of(HostModel host) =>
        host switch
        {
            HostModel.None => new("Microsoft.NET.Sdk", null, []),
            HostModel.GenericHost => new("Microsoft.NET.Sdk", "Exe", ["Microsoft.Extensions.Hosting"]),
            HostModel.AspNetCore => new("Microsoft.NET.Sdk.Web", null, []),
            HostModel.WebAssembly => new("Microsoft.NET.Sdk.BlazorWebAssembly", null, ["Microsoft.AspNetCore.Components.WebAssembly"]),
            _ => throw new ArgumentOutOfRangeException(nameof(host), host, null),
        };

    /// <summary>
    ///     A throwaway project of a host model, which references the packages of the host model.
    /// </summary>
    /// <param name="host">The host model.</param>
    /// <param name="targetFramework">The target framework.</param>
    /// <param name="centralVersions">
    ///     Whether the versions are left to <c>Directory.Packages.props</c> (central package management); otherwise each reference names the
    ///     version the repository pins.
    /// </param>
    /// <returns>The project, to add to.</returns>
    public static ProjectCreator Project(HostModel host, string targetFramework, bool centralVersions = false)
    {
        var shape = Of(host);
        var project = ProjectCreator
                     .Templates.SdkCsproj(sdk: shape.Sdk, targetFramework: targetFramework, outputType: shape.OutputType)
                     .Property("RootNamespace", HostPrograms.RootNamespace);
        foreach (var package in shape.Packages)
        {
            project.ItemPackageReference(package, centralVersions ? null : Repository.PackageVersion(package, targetFramework));
        }

        return project;
    }
}
