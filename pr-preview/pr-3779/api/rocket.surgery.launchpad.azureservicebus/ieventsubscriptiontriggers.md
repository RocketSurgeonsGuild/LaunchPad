# IEventSubscriptionTriggers

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.azureservicebus.md)
- Version: `2.0.1-pr.1707`
- Namespace: `Rocket.Surgery.LaunchPad.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3779-merge.Sha.a833fd60c517e0cf907a5d4fdc1d880df6dea90a/eventing/src/AzureServiceBus/IEventSubscriptionTriggers.cs)

What receives the events of every [EventSubscription](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.azureservicebus/eventsubscription.md) in place of the receiver that runs for as long as the application does. Where one is registered that receiver never starts, so no event is received by both.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AzureServiceBus;

public interface IEventSubscriptionTriggers
{
    // ...
}
```
