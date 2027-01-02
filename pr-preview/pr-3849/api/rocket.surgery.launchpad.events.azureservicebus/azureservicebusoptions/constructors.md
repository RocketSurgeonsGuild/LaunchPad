# AzureServiceBusOptions Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.AzureServiceBus](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.azureservicebus.md)
- Type: [AzureServiceBusOptions](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions.md)
- Kind: `Constructors`
- Members: `1`

Where the event hosts over Azure Service Bus send and receive their events, and how. Set [AzureServiceBusOptions.FullyQualifiedNamespace](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#fullyqualifiednamespace) and [AzureServiceBusOptions.Credential](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#credential), or [AzureServiceBusOptions.ConnectionString](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#connectionstring). The topics and subscriptions are not the application's to create: whatever deploys the namespace does.

<a id="constructor"></a>

## AzureServiceBusOptions

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/eventing/src/Events.AzureServiceBus/AzureServiceBusOptions.cs#L52-L115)

```csharp
public sealed class AzureServiceBusOptions
{
    public AzureServiceBusOptions()
    {
        // ...
    }
}
```
