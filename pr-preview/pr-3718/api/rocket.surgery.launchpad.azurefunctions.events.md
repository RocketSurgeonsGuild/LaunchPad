# Rocket.Surgery.LaunchPad.AzureFunctions.Events

- Package: `Rocket.Surgery.LaunchPad.AzureFunctions.Events`
- Version: `2.0.1-pr.1709`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/eventing/src/AzureFunctions.Events)
- NuGet: [Rocket.Surgery.LaunchPad.AzureFunctions.Events](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.AzureFunctions.Events)

## Namespaces

### Rocket.Surgery.LaunchPad.AzureFunctions.Events

- [OutboxTimer](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer.md) -- `class` `sealed` -- The function that sends the committed events of every outbox of the application, and deletes old events from its inboxes. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer/fields.md#schedulesetting), which has to be set.

### Rocket.Surgery.LaunchPad.AzureFunctions.Joints

- [OutboxTimerJoint](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimerjoint.md) -- `class` `sealed` -- Leaves sending the outbox and cleaning the inbox to the [OutboxTimer](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer.md): Azure Functions may stop an application while no function runs, so its background services can't be relied on. Implements the `Joints.IServiceJoint`
