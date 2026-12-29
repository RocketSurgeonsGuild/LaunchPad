using AzureServiceBus.Tests.Broker;

// Says where it listens on its first two lines, and then a line for each message, until it is killed.
using var broker = new FakeServiceBus();
broker.Taken += message => Console.WriteLine($"{message.Topic} {message.ContentType} {message.Properties["cloudEvents_type"]} {message.Body}");
Console.WriteLine(broker.ConnectionString);
Console.WriteLine(broker.AdministrationConnectionString);
await Task.Delay(Timeout.Infinite);
