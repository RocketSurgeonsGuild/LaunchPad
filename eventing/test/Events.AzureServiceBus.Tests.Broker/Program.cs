using Events.AzureServiceBus.Tests.Broker;

// Has the subscriptions it is given (topic/subscription), says where it listens on its first line, and then a line for each message that is sent
// and for each that is settled, until it is killed.
using var broker = new FakeServiceBus();
foreach (var path in args) broker.Subscribe(path.Split('/')[0], path.Split('/')[1]);
broker.Taken += message => Console.WriteLine($"{message.Topic} {message.ContentType} {message.Properties["cloudEvents_type"]} {message.Body}");
broker.Settling += settled => Console.WriteLine($"{settled.Subscription} {settled.Outcome} {settled.DeliveryCount}");
Console.WriteLine(broker.ConnectionString);
await Task.Delay(Timeout.Infinite);
