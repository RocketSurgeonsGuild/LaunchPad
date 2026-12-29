# IEventSubscriptionTriggers

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus](/LaunchPad/pr-preview/pr-3602/api/rocket.surgery.launchpad.azureservicebus.md)
- Version: `2.0.1-pr.1480`
- Namespace: `Rocket.Surgery.LaunchPad.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3602-merge.Sha.573521fc5de4072ea89f41b335dd2ad1219054bc/src/AzureServiceBus/IEventSubscriptionTriggers.cs)

What receives the events of every [EventSubscription](/LaunchPad/pr-preview/pr-3602/api/rocket.surgery.launchpad.azureservicebus/eventsubscription.md) in place of the receiver that runs for as long as the application does. Where one is registered that receiver never starts, so no event is received by both.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AzureServiceBus;

public interface IEventSubscriptionTriggers
{
    // ...
}
```
