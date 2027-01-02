# OutboxTimer Fields

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.producers.azurefunctions.md)
- Type: [OutboxTimer](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer.md)
- Kind: `Fields`
- Members: `2`

The function that sends the committed events of every outbox of the application. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.producers.azurefunctions/outboxtimer/fields.md#schedulesetting), which has to be set.

<a id="functionname"></a>

## FunctionName

- Name: `FunctionName`
- Modifiers: `static` `const`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3851-merge.Sha.226f54c1c0a42358722f3da7bcb37220b212a947/eventing/src/Events.Producers.AzureFunctions/OutboxTimer.cs)

The function's name.

```csharp
public const static string FunctionName
```

<a id="schedulesetting"></a>

## ScheduleSetting

- Name: `ScheduleSetting`
- Modifiers: `static` `const`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3851-merge.Sha.226f54c1c0a42358722f3da7bcb37220b212a947/eventing/src/Events.Producers.AzureFunctions/OutboxTimer.cs)

The application setting that holds the schedule, an NCRONTAB expression such as `0 * * * * *` for every minute.

```csharp
public const static string ScheduleSetting
```
