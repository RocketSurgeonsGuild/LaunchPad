using System.Text.Json;
using Hosting.Tests.Scaffolding;
using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     The settings a project gets are those of its kind, which <c>eng/ProjectKind.props</c> reads from the folder it is in.
/// </summary>
public class ProjectKindTests
{
    // MSBuild evaluates this project as if it were in another folder.
    private const string Folder = "-p:_LaunchPadProjectFolder=";

    private static readonly string Project = RepositoryFiles.SolutionProjects.Single(z => z.EndsWith("/Repository.Tests.csproj", StringComparison.Ordinal));

    [Test]
    [Arguments("grpc/src/Grpc/", "Source", "true", "")]
    [Arguments("eventing/src/Events.Producers.SignalR/", "Source", "true", "")]
    [Arguments("grpc/test/Grpc.Tests/", "Test", "false", "OpenSource")]
    [Arguments("eventing/test/Events.Producers.SignalR.Tests/", "Test", "false", "OpenSource")]
    [Arguments("sample/Sample.Grpc/", "Sample", "false", "")]
    [Arguments("sample/test/Sample.Grpc.Tests/", "Test", "false", "OpenSource")]
    [Arguments("sample/src/Something/", "Sample", "false", "")]
    [Arguments("artifacts/test/Something/", "Other", "false", "")]
    public async Task Should_Give_A_Project_The_Settings_Of_Its_Folder(string folder, string kind, string isPackable, string verifyExemption, CancellationToken cancellationToken)
    {
        var output = await DotnetCli.Run(
            $"msbuild -nologo \"{Project}\" {Folder}{folder} -getProperty:LaunchPadProjectKind -getProperty:IsPackable -getProperty:Verify_SponsorshipExemption",
            RepositoryFiles.Root,
            null,
            cancellationToken
        );
        using var json = JsonDocument.Parse(output[output.IndexOf('{', StringComparison.Ordinal)..]);
        var properties = json.RootElement.GetProperty("Properties");

        await properties.GetProperty("LaunchPadProjectKind").GetString().Should().BeEqualTo(kind);
        await properties.GetProperty("IsPackable").GetString().Should().BeEqualTo(isPackable);
        // one that only eng/Test.props has
        await properties.GetProperty("Verify_SponsorshipExemption").GetString().Should().BeEqualTo(verifyExemption);
    }

    [Test]
    [Arguments("src/Something/")]
    [Arguments("test/Something.Tests/")]
    [Arguments("tools/Something/")]
    [Arguments("eventing/SignalR/")]
    [Arguments("eventing/more/src/SignalR/")]
    [Arguments("docs/src/Something/")]
    public async Task Should_Stop_The_Build_Of_A_Project_Without_A_Kind(string folder, CancellationToken cancellationToken)
    {
        var failure = await Assert.That(() => DotnetCli.Run($"msbuild -nologo \"{Project}\" {Folder}{folder} -t:Restore", RepositoryFiles.Root, null, cancellationToken)).Throws<InvalidOperationException>();

        await failure!.Message.Should().Contain("LPADREPO0001");
        await failure.Message.Should().Contain($"is in {folder}, which doesn't say");
    }
}
