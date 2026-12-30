# IEventSubscriptionTriggers

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.azureservicebus.md)
- Version: `2.0.1-pr.1709`
- Namespace: `Rocket.Surgery.LaunchPad.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/eventing/src/AzureServiceBus/IEventSubscriptionTriggers.cs)

What receives the events of every [EventSubscription](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.azureservicebus/eventsubscription.md) in place of the receiver that runs for as long as the application does. Where one is registered that receiver never starts, so no event is received by both.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AzureServiceBus;

public interface IEventSubscriptionTriggers
{
    // ...
}
```
