# ServiceBusTriggerOptions Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.events.consumers.azureservicebus.azurefunctions.md)
- Type: [ServiceBusTriggerOptions](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.events.consumers.azureservicebus.azurefunctions/servicebustriggeroptions.md)
- Kind: `Constructors`
- Members: `1`

How the Azure Functions host reaches the namespace the event hosts receive from. What handles the events reads `AzureServiceBus.AzureServiceBusOptions`, as in an application that is always running.

<a id="constructor"></a>

## ServiceBusTriggerOptions

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3611-merge.Sha.805e986a9051b50fd497dce7c4cf899c09035ad4/eventing/src/Events.Consumers.AzureServiceBus.AzureFunctions/ServiceBusTriggerOptions.cs#L28)

```csharp
public sealed class ServiceBusTriggerOptions
{
    public ServiceBusTriggerOptions()
    {
        // ...
    }
}
```
