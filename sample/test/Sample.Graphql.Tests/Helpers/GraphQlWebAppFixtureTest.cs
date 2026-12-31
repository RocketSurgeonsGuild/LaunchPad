using Sample.Testing;

using Serilog.Events;

namespace Sample.Graphql.Tests.Helpers;

/// <summary>
///     A test that runs against its own graphql web app.
/// </summary>
public abstract class GraphQlWebAppFixtureTest(LogEventLevel logEventLevel = LogEventLevel.Verbose) : WebAppFixtureTest<Program>(logEventLevel, new GraphQlExtension());
