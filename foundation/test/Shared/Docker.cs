using System.Diagnostics;

using TUnit.Core.Interfaces;

[assembly: Rocket.Surgery.LaunchPad.Tests.DockerTests]

namespace Rocket.Surgery.LaunchPad.Tests;

/// <summary>
///     Something a test is given that runs in a container. Saying so is all it takes: each test that gets one is in the category <c>Docker</c>, and is
///     skipped on a machine without it.
/// </summary>
/// <remarks>It makes its containers in <c>InitializeAsync</c> and not in its constructor, which runs for a skipped test too and fails there.</remarks>
internal interface INeedsDocker;

/// <summary>
///     Finds the tests that are given an <see cref="INeedsDocker" />, by their own arguments: of a class that runs on several databases, only the runs
///     on one in a container. CI always has Docker, so there they fail without it.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly)]
internal sealed class DockerTestsAttribute() : SkipAttribute("Docker isn't running"), ITestDiscoveryEventReceiver
{
    private static readonly Lazy<Task<bool>> _isRunning = new(IsRunning);

    public ValueTask OnTestDiscovered(DiscoveredTestContext context)
    {
        if (NeedsDocker(context.TestDetails)) context.AddCategory("Docker");
        return default;
    }

    public override async Task<bool> ShouldSkip(TestRegisteredContext context) =>
        NeedsDocker(context.TestDetails) && Environment.GetEnvironmentVariable("CI") is not { Length: > 0 } && !await _isRunning.Value;

    private static bool NeedsDocker(TestDetails test) =>
        test.TestClassArguments.Concat(test.TestMethodArguments).Any(argument => argument is INeedsDocker)
     || test.ClassType.GetProperties().Any(property => property.PropertyType.IsAssignableTo(typeof(INeedsDocker)));

    // With its command, as Aspire finds it too.
    private static async Task<bool> IsRunning()
    {
        try
        {
            using var docker = Process.Start(new ProcessStartInfo("docker", ["info"]) { RedirectStandardOutput = true, RedirectStandardError = true })!;
            try
            {
                // One that starts, or hangs, doesn't answer.
                await Task.WhenAll(docker.StandardOutput.ReadToEndAsync(), docker.StandardError.ReadToEndAsync(), docker.WaitForExitAsync()).WaitAsync(TimeSpan.FromSeconds(20));
                return docker.ExitCode == 0;
            }
            catch (TimeoutException)
            {
                docker.Kill();
                return false;
            }
        }
        catch (Exception)
        {
            return false;
        }
    }
}
