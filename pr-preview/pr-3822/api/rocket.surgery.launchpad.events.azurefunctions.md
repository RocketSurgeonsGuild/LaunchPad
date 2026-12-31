# Rocket.Surgery.LaunchPad.Events.AzureFunctions

- Package: `Rocket.Surgery.LaunchPad.Events.AzureFunctions`
- Version: `2.0.1-pr.1551`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3822-merge.Sha.e1b0382b3c2a949a595a9651377586c9d44e6118/eventing/src/Events.AzureFunctions)
- NuGet: [Rocket.Surgery.LaunchPad.Events.AzureFunctions](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.AzureFunctions)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.AzureFunctions

- [OutboxTimer](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimer.md) -- `class` `sealed` -- The function that sends the committed events of every outbox of the application, and deletes old events from its inboxes. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimer/fields.md#schedulesetting), which has to be set.

### Rocket.Surgery.LaunchPad.Events.AzureFunctions.Joints

- [OutboxTimerJoint](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimerjoint.md) -- `class` `sealed` -- Leaves sending the outbox and cleaning the inbox to the [OutboxTimer](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.azurefunctions/outboxtimer.md): Azure Functions may stop an application while no function runs, so its background services can't be relied on. Implements the `Joints.IServiceJoint`
