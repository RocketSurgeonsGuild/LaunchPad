using Sample.Testing;

namespace Sample.Minimal.Tests.Helpers;

/// <summary>
///     A test that runs against its own web app.
/// </summary>
public abstract class WebAppFixtureTest() : RefitClientTest<Program, ISampleClient>(static services => services.AddSampleClient());
