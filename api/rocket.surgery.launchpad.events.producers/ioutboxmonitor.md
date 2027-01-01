# IOutboxMonitor

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-beta.753`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.1371d30c789ba47a278aa2fad084430eb26d5cca/eventing/src/Events.Producers/IOutboxMonitor.cs)

Counts what is in every outbox of the application for its metrics. A background service asks for it again and again. Where that was taken out with [OutboxRegistrationExtensions.RemoveOutboxBackgroundServices(IServiceCollection)](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxregistrationextensions/methods.md#removeoutboxbackgroundservices-iservicecollection), whatever sends the outbox now and then calls it afterwards, such as the timer of an Azure Functions application.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IOutboxMonitor
{
    // ...
}
```

## Methods

- [MeasureAsync(TimeSpan, CancellationToken)](/LaunchPad/api/rocket.surgery.launchpad.events.producers/ioutboxmonitor/methods.md#measureasync-timespan-cancellationtoken) : `Task` `abstract` -- Counts what is in each outbox now, if something listens to the metrics. An outbox that can't be read has none until it can be, which is logged and is no exception.
