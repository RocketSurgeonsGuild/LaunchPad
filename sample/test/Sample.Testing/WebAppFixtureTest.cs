using Alba;

using Sample.Core;

using Serilog.Events;

using TUnit.Core.Interfaces;

namespace Sample.Testing;

/// <summary>
///     A test that runs against its own web app.
/// </summary>
/// <remarks>
///     TUnit runs the tests of a class in parallel, and every test shares the in memory database of its web app, so each test starts one of its
///     own (its database is created with it) and there is nothing to reset. The test makes it itself: an attribute, such as
///     <c>[ClassDataSource]</c>, can't name a type parameter.
/// </remarks>
/// <typeparam name="TEntryPoint">The <c>Program</c> of the web app.</typeparam>
/// <param name="logEventLevel">The least level a test's log has.</param>
/// <param name="extensions">What else the tests of the application add to it.</param>
public abstract class WebAppFixtureTest<TEntryPoint>(LogEventLevel logEventLevel = LogEventLevel.Verbose, params IAlbaExtension[] extensions)
    : LoggerTest<TestRecord>(TestRecord.Create(logEventLevel)), IAsyncInitializer, IAsyncDisposable where TEntryPoint : class
{
    private readonly SampleWebAppFixture<TEntryPoint> _fixture = new(extensions);

    /// <inheritdoc />
    public virtual async Task InitializeAsync()
    {
        await _fixture.InitializeAsync();
        _fixture.SetLoggerFactory(CreateLoggerFactory());
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await _fixture.DisposeAsync();
        // a test runner disposes a test one way only, and the base class has its own things to dispose
        ( (IDisposable)this ).Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    ///     The web app.
    /// </summary>
    protected IAlbaHost AlbaHost => _fixture.AlbaHost;

    /// <summary>
    ///     The Service Provider
    /// </summary>
    protected IServiceProvider ServiceProvider => AlbaHost.Services;

    /// <summary>
    ///     A client whose user may do everything.
    /// </summary>
    protected HttpClient CreateClient() => AlbaHost.CreateClient(Scopes.All);
}
