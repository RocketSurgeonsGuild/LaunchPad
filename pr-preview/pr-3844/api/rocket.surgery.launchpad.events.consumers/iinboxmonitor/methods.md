# IInboxMonitor Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [IInboxMonitor](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/iinboxmonitor.md)
- Kind: `Methods`
- Members: `1`

Counts what is in every inbox of the application for its metrics. A background service asks for it again and again. Where that was taken out with [InboxRegistrationExtensions.RemoveInboxBackgroundServices(IServiceCollection)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers/inboxregistrationextensions/methods.md#removeinboxbackgroundservices-iservicecollection), whatever cleans the inbox now and then calls it afterwards, such as the timer of an Azure Functions application.

<a id="measureasync"></a>
<a id="measureasync-timespan-cancellationtoken"></a>

## MeasureAsync(TimeSpan, CancellationToken)

- Name: `MeasureAsync(TimeSpan, CancellationToken)`
- Modifiers: `abstract`
- Returns: `Task`

Counts what is in each inbox now, if something listens to the metrics. An inbox that can't be read has none until it can be, which is logged and is no exception.

```csharp
public interface IInboxMonitor
{
    public abstract Task MeasureAsync(
        TimeSpan next,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `next` (`TimeSpan`)
  How long until the next call. The metrics say what was counted for three times as long, and then nothing.
- `cancellationToken` (`CancellationToken`)
  The cancellation token.

## Returns

`Task` -- A task that completes when it was counted.
