// Every test runs dotnet builds, which wait for one of the BuildSlots of the computer: more tests at once would only wait.
[assembly: ParallelLimiter<BuildsInParallel>]

namespace Sdk.Tests.Scaffolding;

internal static class SessionHooks
{
    [After(TestSession)]
    public static async Task CleanUp()
    {
        foreach (var application in SdkFunctionsTests.Applications)
        {
            if (application.IsCompletedSuccessfully) ( await application ).Dispose();
        }

        PackedSdk.Clean();
    }
}
