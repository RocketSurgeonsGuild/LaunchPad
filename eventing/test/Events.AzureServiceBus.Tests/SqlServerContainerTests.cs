using Rocket.Surgery.LaunchPad.Tests;

namespace Events.AzureServiceBus.Tests;

[ClassDataSource<BrokenSqlServer>]
public class SqlServerContainerTests(BrokenSqlServer server)
{
    [Test]
    public async Task Should_Say_What_The_Server_Wrote_At_Each_Start_When_It_Never_Comes_Up()
    {
        var failure = await Assert.ThrowsAsync<InvalidOperationException>(server.Start);

        await failure.Message.Should().Contain("(start 1 of 2)").And.Contain("(start 2 of 2)").And.Contain("SqlServerManager");
        await failure.Message.Split("superuser password is not specified").Length.Should().BeEqualTo(3);
        await failure.Message.Split("exit code 1.").Length.Should().BeEqualTo(3);
    }
}

/// <summary>PostgreSQL, which ends at once without the password it is configured with, as SQL Server does when it can't run.</summary>
public sealed class BrokenSqlServer : INeedsDocker, IAsyncDisposable
{
    private readonly Lazy<SqlServerContainer> _container = new(static () => new(new() { AcceptEula = "Y", Image = "postgres:18-alpine", StartupTimeoutSeconds = 5 }));

    // The test starts it, as it looks at how that fails.
    public Task Start() => _container.Value.InitializeAsync();

    public ValueTask DisposeAsync() => _container.IsValueCreated ? _container.Value.DisposeAsync() : default;
}
