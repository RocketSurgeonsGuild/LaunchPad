# IInboxCleaner Properties

- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3828/api/rocket.surgery.launchpad.events.md)
- Type: [IInboxCleaner](/LaunchPad/pr-preview/pr-3828/api/rocket.surgery.launchpad.events/iinboxcleaner.md)
- Kind: `Properties`
- Members: `1`

Deletes from one inbox the events that were handled longer ago than [InboxOptions.Retention](/LaunchPad/pr-preview/pr-3828/api/rocket.surgery.launchpad.events/inboxoptions/properties.md#retention). LaunchPad registers one for each inbox, which the background service calls unless [InboxOptions.CleanInBackground](/LaunchPad/pr-preview/pr-3828/api/rocket.surgery.launchpad.events/inboxoptions/properties.md#cleaninbackground) is off.

<a id="inbox"></a>

## Inbox

- Name: `Inbox`
- Modifiers: `abstract` `get`
- Returns: `string`

The inbox's name.

```csharp
public abstract string Inbox { get; }
```
