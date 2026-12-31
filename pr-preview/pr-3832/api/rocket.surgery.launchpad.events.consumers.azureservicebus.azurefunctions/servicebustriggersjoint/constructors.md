# ServiceBusTriggersJoint Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions](/LaunchPad/pr-preview/pr-3832/api/rocket.surgery.launchpad.events.consumers.azureservicebus.azurefunctions.md)
- Type: [ServiceBusTriggersJoint](/LaunchPad/pr-preview/pr-3832/api/rocket.surgery.launchpad.events.consumers.azureservicebus.azurefunctions/servicebustriggersjoint.md)
- Kind: `Constructors`
- Members: `1`

Receives the events of the application's event hosts with Service Bus triggers, one function for each event, in place of the receiver of an application that is always running: Azure Functions stops an application while no function runs, and starts it for a message. Implements the `Joints.IServiceJoint`

<a id="constructor"></a>

## ServiceBusTriggersJoint

- Name: `Constructor`

```csharp
public sealed class ServiceBusTriggersJoint
{
    public ServiceBusTriggersJoint()
    {
        // ...
    }
}
```
