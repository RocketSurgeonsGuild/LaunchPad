# Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions

- Package: `Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions`
- Version: `2.0.1-beta.753`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.main.Sha.1371d30c789ba47a278aa2fad084430eb26d5cca/eventing/src/Events.Consumers.AzureFunctions)
- NuGet: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions)

## Namespaces

### Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions

- [InboxTimer](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer.md) -- `class` `sealed` -- The function that deletes old events from every inbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [InboxTimer.ScheduleSetting](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer/fields.md#schedulesetting), which has to be set.

### Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions.Joints

- [InboxTimerJoint](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimerjoint.md) -- `class` `sealed` -- Leaves cleaning the inbox to the [InboxTimer](/LaunchPad/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer.md), and takes the background services of the inbox out of the application: Azure Functions may stop an application while no function runs, so a background service can't be relied on. Implements the `Joints.IServiceJoint`
