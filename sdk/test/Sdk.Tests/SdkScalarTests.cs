using Sdk.Tests.Scaffolding;

namespace Sdk.Tests;

/// <summary>
///     An ASP.NET Core application, which has OpenAPI through <c>Rocket.Surgery.LaunchPad.AspNetCore</c>, gets
///     <c>Rocket.Surgery.LaunchPad.Scalar</c>, which serves its documents and the Scalar viewer. <c>LaunchPadEnableScalar</c> set to
///     <c>false</c> leaves it out, and so does <c>LaunchPadEnableAspNetCore</c> set to <c>false</c>.
/// </summary>
/// <param name="targetFramework">The target framework of the throwaway projects.</param>
[TargetFrameworks]
public class SdkScalarTests(string targetFramework)
{
    private const string Scalar = "Rocket.Surgery.LaunchPad.Scalar {LaunchPadVersion} (SDK)";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    /// <summary>
    ///     Only an ASP.NET Core application gets the viewer.
    /// </summary>
    /// <param name="host">The host model.</param>
    /// <param name="expected">Whether the package is added.</param>
    [Test]
    [Arguments(HostModel.AspNetCore, true)]
    [Arguments(HostModel.GenericHost, false)]
    [Arguments(HostModel.WebAssembly, false)]
    public async Task Should_Add_Scalar_To_An_AspNetCore_Application(HostModel host, bool expected)
    {
        using var tree = new SdkTree(await PackedSdk.Pack(), targetFramework);
        tree.AddProject("app", host, HostModelShape.Project(host, targetFramework));

        var evaluation = await tree.Evaluate("app", Cancellation);

        await evaluation.PackageReferences.Contains(Scalar).Should().BeEqualTo(expected);
    }

    /// <summary>
    ///     <c>LaunchPadEnableScalar</c> or <c>LaunchPadEnableAspNetCore</c> set to <c>false</c> leaves the package out.
    /// </summary>
    /// <param name="property">The property the project sets to <c>false</c>.</param>
    [Test]
    [Arguments("LaunchPadEnableScalar")]
    [Arguments("LaunchPadEnableAspNetCore")]
    public async Task Should_Not_Add_Scalar_When_Opted_Out(string property)
    {
        using var tree = new SdkTree(await PackedSdk.Pack(), targetFramework);
        tree.AddProject("app", HostModel.AspNetCore, HostModelShape.Project(HostModel.AspNetCore, targetFramework).Property(property, "false"));

        var evaluation = await tree.Evaluate("app", Cancellation);

        await evaluation.PackageReferences.Contains(Scalar).Should().BeFalse();
        await evaluation.PackageReferences.Should().Contain(reference => reference.StartsWith("Rocket.Surgery.LaunchPad.Hosting ", StringComparison.Ordinal));
    }
}
