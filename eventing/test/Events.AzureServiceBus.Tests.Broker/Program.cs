using Events.AzureServiceBus.Tests.Broker;

// Says where it listens on its first two lines, and then a line for each message that is sent and for each that is settled, until it is killed.
using var broker = new FakeServiceBus();
broker.Taken += message => Console.WriteLine($"{message.Topic} {message.ContentType} {message.Properties["cloudEvents_type"]} {message.Body}");
broker.Settling += settled => Console.WriteLine($"{settled.Subscription} {settled.Outcome} {settled.DeliveryCount}");
Console.WriteLine(broker.ConnectionString);
Console.WriteLine(broker.AdministrationConnectionString);
await Task.Delay(Timeout.Infinite);
