# ServiceBusTriggersJoint Methods

- Package: [Rocket.Surgery.LaunchPad.AzureFunctions.AzureServiceBus](/LaunchPad/pr-preview/pr-3596/api/rocket.surgery.launchpad.azurefunctions.azureservicebus.md)
- Type: [ServiceBusTriggersJoint](/LaunchPad/pr-preview/pr-3596/api/rocket.surgery.launchpad.azurefunctions.azureservicebus/servicebustriggersjoint.md)
- Kind: `Methods`
- Members: `1`

Receives the events of the application's event hosts with Service Bus triggers, one function for each event, in place of the receiver of an application that is always running: Azure Functions stops an application while no function runs, and starts it for a message. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3596-merge.Sha.ecb8e255b21aab64b9fd664532a035ac24ffdf9b/src/AzureFunctions.AzureServiceBus/Joints/ServiceBusTriggersJoint.cs#L28-L36)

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
