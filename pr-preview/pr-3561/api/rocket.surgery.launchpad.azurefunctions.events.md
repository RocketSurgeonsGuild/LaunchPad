# Rocket.Surgery.LaunchPad.AzureFunctions.Events

- Package: `Rocket.Surgery.LaunchPad.AzureFunctions.Events`
- Version: `2.0.1-pr.1452`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3561-merge.Sha.416ab1e402a2409d00f7d15f7f9181e3a18ee2ca/src/AzureFunctions.Events)
- NuGet: [Rocket.Surgery.LaunchPad.AzureFunctions.Events](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.AzureFunctions.Events)

## Namespaces

### Rocket.Surgery.LaunchPad.AzureFunctions.Events

- [OutboxTimer](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer.md) -- `class` `sealed` -- The function that sends the committed events of every outbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer/fields.md#schedulesetting), which has to be set.

### Rocket.Surgery.LaunchPad.AzureFunctions.Joints

- [OutboxTimerJoint](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimerjoint.md) -- `class` -- Leaves sending the outbox to the [OutboxTimer](/LaunchPad/pr-preview/pr-3561/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer.md): Azure Functions may stop an application while no function runs, so its background service can't be relied on to send. Implements the `Joints.IServiceJoint`
