using Azure.Core;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Tests;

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

    [Test]
    [Arguments(null, Namespace)]
    [Arguments(ConnectionString, "other.servicebus.windows.net")]
    public async Task Should_Send_To_The_Namespace(string? connectionString, string expected)
    {
        var credential = new AskedCredential();
        await using var connection = new SendingConnection(Options.Create(Configured(credential, connectionString)), Host.CreateEmptyApplicationBuilder(new()).Environment);

        await using var sender = connection.CreateSender("launches");

        await sender.FullyQualifiedNamespace.Should().BeEqualTo(expected);
        if (connectionString is { }) return;
        await Assert.ThrowsAsync<NotSupportedException>(() => sender.SendMessageAsync(new ServiceBusMessage(), Cancellation));
        await credential.Asked.Should().BeGreaterThan(0);
    }

    // It says what it couldn't do in the log, and goes on trying. Nothing listens on the port of the connection string.
    [Test]
    [Arguments(null, true)]
    [Arguments("Endpoint=sb://localhost:1;SharedAccessKeyName=launchpad;SharedAccessKey=bGF1bmNocGFk;UseDevelopmentEmulator=true", false)]
    public async Task Should_Receive_From_The_Namespace(string? connectionString, bool asksTheCredential)
    {
        var (credential, log) = (new AskedCredential(), new TestLogs());
        var options = Options.Create(Configured(credential, connectionString));
        options.Value.ConfigureClient = static client => client.RetryOptions.MaxRetries = 0;
        await using var services = new ServiceCollection().BuildServiceProvider();
        await using var receiver = new SubscriptionReceiver(
            options,
            [new("RocketLaunched", "launch-control", "Tests.LaunchEvents", static _ => new NoReceiver())],
            [],
            new(options, TimeProvider.System, NullLogger<EventDeliveryHandler>.Instance),
            services,
            TimeProvider.System,
            log.For<SubscriptionReceiver>()
        );

        await receiver.StartAsync(Cancellation);
        await receiver.StartedAsync(Cancellation);
        await Wait.Until(() => log.Errors.Count > 0, Cancellation);
        await receiver.StoppingAsync(Cancellation);
        await receiver.StopAsync(Cancellation);

        await log.Errors.All(error => error.Exception is NotSupportedException).Should().BeEqualTo(asksTheCredential);
        await ( credential.Asked > 0 ).Should().BeEqualTo(asksTheCredential);
    }

    // As above, it asks for the credential before it notices that it is cancelled.
    [Test]
    [Arguments(null, true)]
    [Arguments(ConnectionString, false)]
    public async Task Should_Create_The_Topics_In_The_Namespace(string? connectionString, bool asksTheCredential)
    {
        var credential = new AskedCredential();
        var options = Configured(credential, connectionString);
        options.CreateTopics = true;
        var creator = new TopicCreator(Options.Create(options), [new("launches")], []);

        var failure = await Assert.ThrowsAsync<Exception>(() => creator.StartAsync(new CancellationToken(true)));

        await ( failure is NotSupportedException ).Should().BeEqualTo(asksTheCredential);
        await ( failure is OperationCanceledException ).Should().BeEqualTo(!asksTheCredential);
        await ( credential.Asked > 0 ).Should().BeEqualTo(asksTheCredential);
    }

    private static AzureServiceBusOptions Configured(TokenCredential credential, string? connectionString) =>
        new() { FullyQualifiedNamespace = Namespace, Credential = credential, ConnectionString = connectionString };

    private sealed class NoReceiver : IEventReceiver
    {
        public ValueTask<Outcome> ReceiveAsync(IncomingEvent incoming, CancellationToken cancellationToken) => throw new InvalidOperationException("Nothing is received here.");
    }

    private sealed class AskedCredential : TokenCredential
    {
        private int _asked;

        public int Asked => _asked;

        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken) => throw Refuse();

        public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext requestContext, CancellationToken cancellationToken) => throw Refuse();

        private NotSupportedException Refuse()
        {
            Interlocked.Increment(ref _asked);
            return new();
        }
    }
}
