# AzureServiceBusOptions Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.AzureServiceBus](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus.md)
- Type: [AzureServiceBusOptions](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions.md)
- Kind: `Constructors`
- Members: `1`

Where the event hosts over Azure Service Bus send and receive their events, and how. Set [AzureServiceBusOptions.FullyQualifiedNamespace](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#fullyqualifiednamespace) and [AzureServiceBusOptions.Credential](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#credential), or [AzureServiceBusOptions.ConnectionString](/LaunchPad/api/rocket.surgery.launchpad.events.azureservicebus/azureservicebusoptions/properties.md#connectionstring). The topics and subscriptions are not the application's to create: whatever deploys the namespace does.

<a id="constructor"></a>

## AzureServiceBusOptions

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.5c411190f96da11015781f9228e881f95e141928/eventing/src/Events.AzureServiceBus/AzureServiceBusOptions.cs#L52-L115)

```csharp
public sealed class AzureServiceBusOptions
{
    public AzureServiceBusOptions()
    {
        // ...
    }
}
```
