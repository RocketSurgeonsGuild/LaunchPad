# ServiceBusTriggersJoint Methods

- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus.AzureFunctions](/LaunchPad/pr-preview/pr-3615/api/rocket.surgery.launchpad.azureservicebus.azurefunctions.md)
- Type: [ServiceBusTriggersJoint](/LaunchPad/pr-preview/pr-3615/api/rocket.surgery.launchpad.azureservicebus.azurefunctions/servicebustriggersjoint.md)
- Kind: `Methods`
- Members: `1`

Receives the events of the application's event hosts with Service Bus triggers, one function for each event, in place of the receiver of an application that is always running: Azure Functions stops an application while no function runs, and starts it for a message. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3615-merge.Sha.d1d8f79b1862bf92b243ecbd7eeb8723ee36b1a4/src/AzureServiceBus.AzureFunctions/Joints/ServiceBusTriggersJoint.cs#L27-L35)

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
