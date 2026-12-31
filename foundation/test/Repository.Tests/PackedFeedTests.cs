using System.Text.RegularExpressions;

using Builds.TestSupport;

namespace Repository.Tests;

/// <summary>
///     The version the packages of a test run have.
/// </summary>
public partial class PackedFeedTests
{
    /// <summary>
    ///     A part of a version that has digits only can't begin with a zero, and NuGet fails the restore of such a version without saying why.
    /// </summary>
    /// <param name="run">The ID of a run, whose first eight characters can be digits only.</param>
    [Test]
    [Arguments("06741573-0000-0000-0000-000000000000")]
    [Arguments("16741573-0000-0000-0000-000000000000")]
    [Arguments("0674157a-0000-0000-0000-000000000000")]
    public async Task Should_Have_A_Version_That_Is_Valid(string run) =>
        await SemanticVersion.IsMatch(PackedFeed.VersionOf("tests", Guid.Parse(run))).Should().BeTrue();

    // A prerelease version as https://semver.org has it.
    [GeneratedRegex(@"^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)-(0|[1-9][0-9]*|[0-9]*[a-zA-Z-][0-9a-zA-Z-]*)(\.(0|[1-9][0-9]*|[0-9]*[a-zA-Z-][0-9a-zA-Z-]*))*\z")]
    private static partial Regex SemanticVersion { get; }
}
