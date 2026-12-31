# IInboxCleaner

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.md)
- Version: `2.0.1-pr.1888`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3825-merge.Sha.2eb4aa6ca855bf890d6ced35911f5ed6ac3b9f27/eventing/src/Events/IInboxCleaner.cs)

Deletes from one inbox the events that were handled longer ago than [InboxOptions.Retention](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events/inboxoptions/properties.md#retention). LaunchPad registers one for each inbox, which the background service calls unless [InboxOptions.CleanInBackground](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events/inboxoptions/properties.md#cleaninbackground) is off.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IInboxCleaner
{
    // ...
}
```

## Properties

- [Inbox](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events/iinboxcleaner/properties.md#inbox) : `string` `abstract` `get` -- The inbox's name.

## Methods

- [CleanAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events/iinboxcleaner/methods.md#cleanasync-cancellationtoken) : `Task` `abstract` -- Deletes every event that is too old.
- [VerifyAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events/iinboxcleaner/methods.md#verifyasync-cancellationtoken) : `Task` `abstract` -- Checks that the inbox can be kept in the application's database at all.
