using Azure.Core;
using Azure.Messaging.ServiceBus;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

namespace Events.AzureServiceBus.Tests;

/// <summary>Which namespace an application connects to and as whom. Nothing here reaches a broker.</summary>
public class AzureServiceBusConnectionTests
{
    private const string Namespace = "launchpad.servicebus.windows.net";
    private const string ConnectionString = "Endpoint=sb://other.servicebus.windows.net/;SharedAccessKeyName=launchpad;SharedAccessKey=bGF1bmNocGFk";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    // As an application in Azure does, with its managed identity.
    [Test]
    public async Task Should_Connect_To_The_Namespace_With_The_Credential()
    {
        var options = new AzureServiceBusOptions { FullyQualifiedNamespace = Namespace, Credential = new AskedCredential() };

        await using var client = AzureServiceBusConnection.CreateClient(options, new() { TransportType = ServiceBusTransportType.AmqpWebSockets });

        await client.FullyQualifiedNamespace.Should().BeEqualTo(Namespace);
        await client.TransportType.Should().BeEqualTo(ServiceBusTransportType.AmqpWebSockets);
        // Before a request is sent the credential is asked, which this one answers with an exception.
        await using var sender = client.CreateSender("launches");
        await Assert.ThrowsAsync<NotSupportedException>(() => sender.SendMessageAsync(new ServiceBusMessage(), Cancellation));
        await Assert.ThrowsAsync<NotSupportedException>(() => AzureServiceBusConnection.CreateAdministrationClient(options).TopicExistsAsync("launches", Cancellation));
    }

    [Test]
    public async Task Should_Take_The_Connection_String_In_Place_Of_The_Credential()
    {
        var options = new AzureServiceBusOptions { FullyQualifiedNamespace = Namespace, Credential = new AskedCredential(), ConnectionString = ConnectionString };

        await using var client = AzureServiceBusConnection.CreateClient(options, new());

        await client.FullyQualifiedNamespace.Should().BeEqualTo("other.servicebus.windows.net");
    }

    // The client that creates topics doesn't say what it connects to, but it asks for the credential before it notices that it is cancelled.
    [Test]
    public async Task Should_Manage_The_Topics_With_The_Connection_String_In_Place_Of_The_Credential()
    {
        var options = new AzureServiceBusOptions { FullyQualifiedNamespace = Namespace, Credential = new AskedCredential() };
        var cancelled = new CancellationToken(true);
        await Assert.ThrowsAsync<NotSupportedException>(() => AzureServiceBusConnection.CreateAdministrationClient(options).TopicExistsAsync("launches", cancelled));

        options.ConnectionString = ConnectionString;

        await Assert.That(() => AzureServiceBusConnection.CreateAdministrationClient(options).TopicExistsAsync("launches", cancelled)).Throws<OperationCanceledException>();
    }

    [Test]
    [Arguments(null, false)]
    [Arguments("", true)]
    [Arguments(Namespace, false)]
    [Arguments(null, true)]
    public async Task Should_Say_What_To_Set_When_The_Options_Name_No_Namespace_Or_Nobody(string? name, bool hasCredential)
    {
        var options = new AzureServiceBusOptions { FullyQualifiedNamespace = name, Credential = hasCredential ? new AskedCredential() : null, ConnectionString = "", AdministrationConnectionString = "" };

        foreach (var connect in new Func<object>[] { () => AzureServiceBusConnection.CreateClient(options, new()), () => AzureServiceBusConnection.CreateAdministrationClient(options) })
        {
            var failure = Assert.Throws<InvalidOperationException>(() => connect());
            await failure.Message.Should().Contain(nameof(AzureServiceBusOptions.FullyQualifiedNamespace)).And.Contain(nameof(AzureServiceBusOptions.ConnectionString));
        }
    }

    private sealed class AskedCredential : TokenCredential
    {
        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken) => throw new NotSupportedException();

        public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext requestContext, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
