using Rocket.Surgery.LaunchPad.Tests;

namespace Events.AzureServiceBus.Tests;

[NeedsDocker]
public class SqlServerContainerTests
{
    [Test]
    public async Task Should_Say_What_The_Server_Wrote_At_Each_Start_When_It_Never_Comes_Up()
    {
        // PostgreSQL ends at once without the password it is configured with, as SQL Server does when it can't run.
        await using var server = new SqlServerContainer(new() { AcceptEula = "Y", Image = "postgres:18-alpine", StartupTimeoutSeconds = 5 });

        var failure = await Assert.ThrowsAsync<InvalidOperationException>(server.InitializeAsync);

        await failure.Message.Should().Contain("(start 1 of 2)").And.Contain("(start 2 of 2)").And.Contain("SqlServerManager");
        await failure.Message.Split("superuser password is not specified").Length.Should().BeEqualTo(3);
        await failure.Message.Split("exit code 1.").Length.Should().BeEqualTo(3);
    }
}
