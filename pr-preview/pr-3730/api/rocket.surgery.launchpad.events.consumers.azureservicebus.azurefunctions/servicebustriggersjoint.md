# ServiceBusTriggersJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.events.consumers.azureservicebus.azurefunctions.md)
- Version: `2.0.1-pr.1760`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3730-merge.Sha.7a6c757b4eaeae18096e9a0a35d2b7a6ec1a9982/eventing/src/Events.Consumers.AzureServiceBus.AzureFunctions/Joints/ServiceBusTriggersJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Receives the events of the application's event hosts with Service Bus triggers, one function for each event, in place of the receiver of an application that is always running: Azure Functions stops an application while no function runs, and starts it for a message. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions.Joints;

public sealed class ServiceBusTriggersJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

An application that receives nothing gets no functions. One that receives, but isn't built as an Azure Functions application, fails when it starts.

## Constructors

- [ServiceBusTriggersJoint](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.events.consumers.azureservicebus.azurefunctions/servicebustriggersjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.events.consumers.azureservicebus.azurefunctions/servicebustriggersjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
