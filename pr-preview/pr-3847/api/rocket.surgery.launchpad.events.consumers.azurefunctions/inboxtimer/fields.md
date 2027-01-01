# InboxTimer Fields

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.consumers.azurefunctions.md)
- Type: [InboxTimer](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer.md)
- Kind: `Fields`
- Members: `2`

The function that deletes old events from every inbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [InboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.consumers.azurefunctions/inboxtimer/fields.md#schedulesetting), which has to be set.

<a id="functionname"></a>

## FunctionName

- Name: `FunctionName`
- Modifiers: `static` `const`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3847-merge.Sha.02d4fbb473cfa7b1f418a913236ffea3eac03479/eventing/src/Events.Consumers.AzureFunctions/InboxTimer.cs)

The function's name.

```csharp
public const static string FunctionName
```

<a id="schedulesetting"></a>

## ScheduleSetting

- Name: `ScheduleSetting`
- Modifiers: `static` `const`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3847-merge.Sha.02d4fbb473cfa7b1f418a913236ffea3eac03479/eventing/src/Events.Consumers.AzureFunctions/InboxTimer.cs)

The application setting that holds the schedule, an NCRONTAB expression such as `0 0 * * * *` for every hour.

```csharp
public const static string ScheduleSetting
```
