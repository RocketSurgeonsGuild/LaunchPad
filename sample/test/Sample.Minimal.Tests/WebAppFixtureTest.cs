using Sample.Testing;

namespace Sample.Scenarios;

/// <summary>
///     A test that runs against its own web app, and what the scenarios have to know of it.
/// </summary>
public abstract class WebAppFixtureTest() : RefitClientTest<Program, ISampleClient>(static services => services.AddSampleClient())
{
    /// <summary>The route of the rockets.</summary>
    protected const string Rockets = "/v1/rockets";

    /// <summary>The route of the launch records.</summary>
    protected const string LaunchRecords = "/v1/launch-records";
}
