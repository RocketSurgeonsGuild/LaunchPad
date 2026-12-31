# ServiceBusTriggerOptions Constructors

- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus.AzureFunctions](/LaunchPad/pr-preview/pr-3769/api/rocket.surgery.launchpad.azureservicebus.azurefunctions.md)
- Type: [ServiceBusTriggerOptions](/LaunchPad/pr-preview/pr-3769/api/rocket.surgery.launchpad.azureservicebus.azurefunctions/servicebustriggeroptions.md)
- Kind: `Constructors`
- Members: `1`

How the Azure Functions host reaches the namespace the event hosts receive from. What handles the events reads `AzureServiceBus.AzureServiceBusOptions`, as in an application that is always running.

<a id="constructor"></a>

## ServiceBusTriggerOptions

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3769-merge.Sha.e445a023880981bae25a43cb93e02a874eafa533/eventing/src/AzureServiceBus.AzureFunctions/ServiceBusTriggerOptions.cs#L27)

```csharp
public sealed class ServiceBusTriggerOptions
{
    public ServiceBusTriggerOptions()
    {
        // ...
    }
}
```
