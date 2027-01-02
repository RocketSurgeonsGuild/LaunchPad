# Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions

- Package: `Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions`
- Version: `2.0.1-pr.1591`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/eventing/src/Events.Consumers.AzureFunctions)
- NuGet: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions

- [InboxTimer](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer.md) -- `class` `sealed` -- The function that deletes old events from every inbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [InboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer/fields.md#schedulesetting), which has to be set.

### Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions.Joints

- [InboxTimerJoint](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimerjoint.md) -- `class` `sealed` -- Leaves cleaning the inbox to the [InboxTimer](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer.md), and takes the background services of the inbox out of the application: Azure Functions may stop an application while no function runs, so a background service can't be relied on. Implements the `Joints.IServiceJoint`
