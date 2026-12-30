# IInboxCleaner

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1500`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3613-merge.Sha.8e999efd5d3dc93e276ef0c00ab440f5e44aaa3c/src/Foundation.Events/IInboxCleaner.cs)

Deletes from one inbox the events that were handled longer ago than [InboxOptions.Retention](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.foundation.events/inboxoptions/properties.md#retention). LaunchPad registers one for each inbox, which the background service calls unless [InboxOptions.CleanInBackground](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.foundation.events/inboxoptions/properties.md#cleaninbackground) is off.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IInboxCleaner
{
    // ...
}
```

## Properties

- [Inbox](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.foundation.events/iinboxcleaner/properties.md#inbox) : `string` `abstract` `get` -- The inbox's name.

## Methods

- [CleanAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.foundation.events/iinboxcleaner/methods.md#cleanasync-cancellationtoken) : `Task` `abstract` -- Deletes every event that is too old.
- [VerifyAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.foundation.events/iinboxcleaner/methods.md#verifyasync-cancellationtoken) : `Task` `abstract` -- Checks that the inbox can be kept in the application's database at all.
