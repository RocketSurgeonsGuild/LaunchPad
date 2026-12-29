# ServiceBusTriggersJoint Methods

- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus.AzureFunctions](/LaunchPad/pr-preview/pr-3603/api/rocket.surgery.launchpad.azureservicebus.azurefunctions.md)
- Type: [ServiceBusTriggersJoint](/LaunchPad/pr-preview/pr-3603/api/rocket.surgery.launchpad.azureservicebus.azurefunctions/servicebustriggersjoint.md)
- Kind: `Methods`
- Members: `1`

Receives the events of the application's event hosts with Service Bus triggers, one function for each event, in place of the receiver of an application that is always running: Azure Functions stops an application while no function runs, and starts it for a message. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3603-merge.Sha.379ab10583389487d7f714a02cc110d6f63c8e0c/src/AzureServiceBus.AzureFunctions/Joints/ServiceBusTriggersJoint.cs#L27-L35)

Register the Service part.

```csharp
public class ServiceBusTriggersJoint
{
    public void Register(
        IDovetailContext context,
        IServiceCollection services)
    {
        // ...
    }
}
```

## Parameters

- `context` (`IDovetailContext`)
- `services` (`IServiceCollection`)
