# Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions

- Package: `Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions`
- Version: `2.0.1-pr.1589`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3844-merge.Sha.94a9bb09c6bccdaf062caa1d0e476c78e714ee74/eventing/src/Events.Producers.AzureFunctions)
- NuGet: [Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions

- [OutboxTimer](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer.md) -- `class` `sealed` -- The function that sends the committed events of every outbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer/fields.md#schedulesetting), which has to be set.

### Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions.Joints

- [OutboxTimerJoint](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimerjoint.md) -- `class` `sealed` -- Leaves sending the outbox to the [OutboxTimer](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer.md), and takes the background services of the outbox out of the application: Azure Functions may stop an application while no function runs, so a background service can't be relied on. Implements the `Joints.IServiceJoint`
