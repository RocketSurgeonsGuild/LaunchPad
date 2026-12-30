# OutboxTimer Fields

- Package: [Rocket.Surgery.LaunchPad.AzureFunctions.Events](/LaunchPad/pr-preview/pr-3692/api/rocket.surgery.launchpad.azurefunctions.events.md)
- Type: [OutboxTimer](/LaunchPad/pr-preview/pr-3692/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer.md)
- Kind: `Fields`
- Members: `2`

The function that sends the committed events of every outbox of the application, and deletes old events from its inboxes. Azure Functions finds it in this package, so the application declares nothing; its schedule is the application setting [OutboxTimer.ScheduleSetting](/LaunchPad/pr-preview/pr-3692/api/rocket.surgery.launchpad.azurefunctions.events/outboxtimer/fields.md#schedulesetting), which has to be set.

<a id="functionname"></a>

## FunctionName

- Name: `FunctionName`
- Modifiers: `static` `const`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3692-merge.Sha.5c7c7996ae17ecf6039525745f3ea8fbece04531/src/AzureFunctions.Events/OutboxTimer.cs)

The function's name.

```csharp
public const static string FunctionName
```

<a id="schedulesetting"></a>

## ScheduleSetting

- Name: `ScheduleSetting`
- Modifiers: `static` `const`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3692-merge.Sha.5c7c7996ae17ecf6039525745f3ea8fbece04531/src/AzureFunctions.Events/OutboxTimer.cs)

The application setting that holds the schedule, an NCRONTAB expression such as `0 * * * * *` for every minute.

```csharp
public const static string ScheduleSetting
```
