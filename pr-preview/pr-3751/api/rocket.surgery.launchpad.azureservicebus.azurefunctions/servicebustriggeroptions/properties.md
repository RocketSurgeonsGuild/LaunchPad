# ServiceBusTriggerOptions Properties

- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus.AzureFunctions](/LaunchPad/pr-preview/pr-3751/api/rocket.surgery.launchpad.azureservicebus.azurefunctions.md)
- Type: [ServiceBusTriggerOptions](/LaunchPad/pr-preview/pr-3751/api/rocket.surgery.launchpad.azureservicebus.azurefunctions/servicebustriggeroptions.md)
- Kind: `Properties`
- Members: `1`

How the Azure Functions host reaches the namespace the event hosts receive from. What handles the events reads `AzureServiceBus.AzureServiceBusOptions`, as in an application that is always running.

<a id="connection"></a>

## Connection

- Name: `Connection`
- Modifiers: `get; set`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3751-merge.Sha.576bab15f50b22febd8b7180d70d7968248a8e5d/eventing/src/AzureServiceBus.AzureFunctions/ServiceBusTriggerOptions.cs)

The name of the application setting with the connection, `ServiceBus` by default. The setting holds a connection string, or settings that start with the name say which identity to use, such as `ServiceBus__fullyQualifiedNamespace`.

```csharp
public string Connection { get; set; }
```

## Remarks

The host receives, in a process of its own, and it also decides from outside the application when to start it. So neither `AzureServiceBusOptions.ConnectionString` nor `AzureServiceBusOptions.Credential` can tell it.
