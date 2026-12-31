using Sample.Testing;

namespace Sample.Scenarios;

/// <summary>
///     A test that runs against its own web app, and what the scenarios have to know of it.
/// </summary>
public abstract class WebAppFixtureTest() : RefitClientTest<Program, ISampleClient>(static services => services.AddSampleClient())
{
    /// <summary>The route of the rockets.</summary>
    protected const string Rockets = "/v1/rocket";

    /// <summary>The route of the launch records.</summary>
    protected const string LaunchRecords = "/v1/launch-record";
}

/// <summary>The names this server gives its operations, where the scenarios use another.</summary>
internal static class OperationNames
{
    public static Task DeleteRocket(this ISampleClient client, Guid id, string if_Match) => client.RemoveRocket(id, if_Match);
}
