// Every test runs dotnet builds, which wait for one of the BuildSlots of the computer: more tests at once would only wait.
[assembly: ParallelLimiter<BuildsInParallel>]

namespace Hosting.Tests.Scaffolding;

internal static class SessionHooks
{
    [After(TestSession)]
    public static void CleanUp() => PackedHosting.Clean();
}
