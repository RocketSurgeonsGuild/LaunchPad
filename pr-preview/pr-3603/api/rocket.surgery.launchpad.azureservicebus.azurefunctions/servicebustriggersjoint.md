# ServiceBusTriggersJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus.AzureFunctions](/LaunchPad/pr-preview/pr-3603/api/rocket.surgery.launchpad.azureservicebus.azurefunctions.md)
- Version: `2.0.1-pr.1480`
- Namespace: `Rocket.Surgery.LaunchPad.AzureServiceBus.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3603-merge.Sha.379ab10583389487d7f714a02cc110d6f63c8e0c/src/AzureServiceBus.AzureFunctions/Joints/ServiceBusTriggersJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Receives the events of the application's event hosts with Service Bus triggers, one function for each event, in place of the receiver of an application that is always running: Azure Functions stops an application while no function runs, and starts it for a message. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AzureServiceBus.Joints;

public class ServiceBusTriggersJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

An application that receives nothing gets no functions. One that receives, but isn't built as an Azure Functions application, fails when it starts.

## Constructors

- [ServiceBusTriggersJoint](/LaunchPad/pr-preview/pr-3603/api/rocket.surgery.launchpad.azureservicebus.azurefunctions/servicebustriggersjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3603/api/rocket.surgery.launchpad.azureservicebus.azurefunctions/servicebustriggersjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
