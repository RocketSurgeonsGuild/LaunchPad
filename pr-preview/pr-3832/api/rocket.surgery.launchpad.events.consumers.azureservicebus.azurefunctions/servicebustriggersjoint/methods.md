# ServiceBusTriggersJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions](/LaunchPad/pr-preview/pr-3832/api/rocket.surgery.launchpad.events.consumers.azureservicebus.azurefunctions.md)
- Type: [ServiceBusTriggersJoint](/LaunchPad/pr-preview/pr-3832/api/rocket.surgery.launchpad.events.consumers.azureservicebus.azurefunctions/servicebustriggersjoint.md)
- Kind: `Methods`
- Members: `1`

Receives the events of the application's event hosts with Service Bus triggers, one function for each event, in place of the receiver of an application that is always running: Azure Functions stops an application while no function runs, and starts it for a message. Implements the `Joints.IServiceJoint`

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3832-merge.Sha.4a22a25bc9681faa9dfdd1a0726ff65176030c8d/eventing/src/Events.Consumers.AzureServiceBus.AzureFunctions/Joints/ServiceBusTriggersJoint.cs#L25-L33)

Register the Service part.

```csharp
public sealed class ServiceBusTriggersJoint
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
