# IInboxCleaner Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3692/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [IInboxCleaner](/LaunchPad/pr-preview/pr-3692/api/rocket.surgery.launchpad.foundation.events/iinboxcleaner.md)
- Kind: `Properties`
- Members: `1`

Deletes from one inbox the events that were handled longer ago than [InboxOptions.Retention](/LaunchPad/pr-preview/pr-3692/api/rocket.surgery.launchpad.foundation.events/inboxoptions/properties.md#retention). LaunchPad registers one for each inbox, which the background service calls unless [InboxOptions.CleanInBackground](/LaunchPad/pr-preview/pr-3692/api/rocket.surgery.launchpad.foundation.events/inboxoptions/properties.md#cleaninbackground) is off.

<a id="inbox"></a>

## Inbox

- Name: `Inbox`
- Modifiers: `abstract` `get`
- Returns: `string`

The inbox's name.

```csharp
public abstract string Inbox { get; }
```
