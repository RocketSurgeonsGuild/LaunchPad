# IInboxCleaner Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [IInboxCleaner](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers/iinboxcleaner.md)
- Kind: `Properties`
- Members: `1`

Deletes from one inbox the events that were handled longer ago than [InboxOptions.Retention](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers/inboxoptions/properties.md#retention). LaunchPad registers one for each inbox, which the background service calls unless [InboxOptions.CleanInBackground](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.consumers/inboxoptions/properties.md#cleaninbackground) is off, or the timer of an Azure Functions application in its place.

<a id="inbox"></a>

## Inbox

- Name: `Inbox`
- Modifiers: `abstract` `get`
- Returns: `string`

The inbox's name.

```csharp
public abstract string Inbox { get; }
```
