# IEventSubscriptionTriggers

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus.md)
- Version: `2.0.1-beta.652`
- Namespace: `Rocket.Surgery.LaunchPad.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.11ce9f673da14456625619a8a5431833dc87b902/src/AzureServiceBus/IEventSubscriptionTriggers.cs)

What receives the events of every [EventSubscription](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/eventsubscription.md) in place of the receiver that runs for as long as the application does. Where one is registered that receiver never starts, so no event is received by both.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AzureServiceBus;

public interface IEventSubscriptionTriggers
{
    // ...
}
```
