using Sdk.Tests.Scaffolding;

namespace Sdk.Tests;

/// <summary>
///     An application that references Microsoft.Extensions.ServiceDiscovery itself gets <c>Rocket.Surgery.LaunchPad.Foundation</c>, whose
///     joints give every <c>HttpClient</c> service discovery and retries: a console tool or a worker that calls other services by the names
///     an Aspire AppHost gives them needs no line of its own for it.
/// </summary>
/// <param name="targetFramework">The target framework of the throwaway projects.</param>
[TargetFrameworks]
public class SdkServiceDiscoveryTests(string targetFramework)
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Add_Foundation_For_A_Direct_Service_Discovery_Reference()
    {
        using var tree = new SdkTree(await PackedSdk.Pack(), targetFramework);
        tree.AddProject(
            "app",
            HostModel.GenericHost,
            HostModelShape.Project(HostModel.GenericHost, targetFramework).ItemPackageReference("Microsoft.Extensions.ServiceDiscovery", PinnedVersion("Microsoft.Extensions.ServiceDiscovery"))
        );

        await Verify(await tree.Evaluate("app", Cancellation));
    }

    /// <summary>
    ///     Without a host there are no joints to apply, so a library is left as it is.
    /// </summary>
    [Test]
    public async Task Should_Not_Add_Foundation_To_A_Library()
    {
        using var tree = new SdkTree(await PackedSdk.Pack(), targetFramework);
        tree.AddProject(
            "library",
            HostModel.None,
            HostModelShape.Project(HostModel.None, targetFramework).ItemPackageReference("Microsoft.Extensions.ServiceDiscovery", PinnedVersion("Microsoft.Extensions.ServiceDiscovery"))
        );

        await Verify(await tree.Evaluate("library", Cancellation));
    }

    /// <summary>
    ///     The switch leaves it out.
    /// </summary>
    [Test]
    public async Task Should_Not_Add_Foundation_When_Opted_Out()
    {
        using var tree = new SdkTree(await PackedSdk.Pack(), targetFramework);
        tree.AddProject(
            "app",
            HostModel.GenericHost,
            HostModelShape
               .Project(HostModel.GenericHost, targetFramework)
               .Property("LaunchPadEnableFoundation", "false")
               .ItemPackageReference("Microsoft.Extensions.ServiceDiscovery", PinnedVersion("Microsoft.Extensions.ServiceDiscovery"))
        );

        await Verify(await tree.Evaluate("app", Cancellation));
    }

    private string PinnedVersion(string packageId) => Repository.PackageVersion(packageId, targetFramework);
}
