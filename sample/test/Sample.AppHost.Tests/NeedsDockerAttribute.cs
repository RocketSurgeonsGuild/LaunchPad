using System.Diagnostics;

namespace Sample.AppHost.Tests;

/// <summary>Skips what needs containers on a machine where Docker doesn't run. CI always has it, so there the tests fail without it.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class NeedsDockerAttribute() : SkipAttribute("Docker isn't running")
{
    public override async Task<bool> ShouldSkip(TestRegisteredContext context)
    {
        if (Environment.GetEnvironmentVariable("CI") is { Length: > 0 }) return false;
        try
        {
            // Aspire finds Docker with its command too.
            using var docker = Process.Start(new ProcessStartInfo("docker", "info") { RedirectStandardOutput = true, RedirectStandardError = true })!;
            await Task.WhenAll(docker.StandardOutput.ReadToEndAsync(), docker.StandardError.ReadToEndAsync(), docker.WaitForExitAsync());
            return docker.ExitCode != 0;
        }
        catch (Exception)
        {
            return true;
        }
    }
}
