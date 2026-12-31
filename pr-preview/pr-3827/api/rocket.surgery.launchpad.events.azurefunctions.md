# Rocket.Surgery.LaunchPad.Events.AzureFunctions

- Package: `Rocket.Surgery.LaunchPad.Events.AzureFunctions`
- Version: `2.0.1-pr.1896`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3827-merge.Sha.bbafaa33c538f5165f8c13911dad0ec6d2c6a4fa/eventing/src/Events.AzureFunctions)
- NuGet: [Rocket.Surgery.LaunchPad.Events.AzureFunctions](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.AzureFunctions)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.AzureFunctions

- [OutboxTimer](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimer.md) -- `class` `sealed` -- The function that sends the committed events of every outbox of the application, and deletes old events from its inboxes. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimer/fields.md#schedulesetting), which has to be set.

### Rocket.Surgery.LaunchPad.Events.AzureFunctions.Joints

- [OutboxTimerJoint](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimerjoint.md) -- `class` `sealed` -- Leaves sending the outbox and cleaning the inbox to the [OutboxTimer](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimer.md): Azure Functions may stop an application while no function runs, so its background services can't be relied on. Implements the `Joints.IServiceJoint`
