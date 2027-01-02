# Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions

- Package: `Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions`
- Version: `2.0.1-pr.1590`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/eventing/src/Events.Producers.AzureFunctions)
- NuGet: [Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions

- [OutboxTimer](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer.md) -- `class` `sealed` -- The function that sends the committed events of every outbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer/fields.md#schedulesetting), which has to be set.

### Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions.Joints

- [OutboxTimerJoint](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimerjoint.md) -- `class` `sealed` -- Leaves sending the outbox to the [OutboxTimer](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer.md), and takes the background services of the outbox out of the application: Azure Functions may stop an application while no function runs, so a background service can't be relied on. Implements the `Joints.IServiceJoint`
