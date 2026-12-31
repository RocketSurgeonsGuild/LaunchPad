# IInboxCleaner

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.events.md)
- Version: `2.0.1-pr.1896`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3827-merge.Sha.bbafaa33c538f5165f8c13911dad0ec6d2c6a4fa/eventing/src/Events/IInboxCleaner.cs)

Deletes from one inbox the events that were handled longer ago than [InboxOptions.Retention](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.events/inboxoptions/properties.md#retention). LaunchPad registers one for each inbox, which the background service calls unless [InboxOptions.CleanInBackground](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.events/inboxoptions/properties.md#cleaninbackground) is off.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IInboxCleaner
{
    // ...
}
```

## Properties

- [Inbox](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.events/iinboxcleaner/properties.md#inbox) : `string` `abstract` `get` -- The inbox's name.

## Methods

- [CleanAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.events/iinboxcleaner/methods.md#cleanasync-cancellationtoken) : `Task` `abstract` -- Deletes every event that is too old.
- [VerifyAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3827/api/rocket.surgery.launchpad.events/iinboxcleaner/methods.md#verifyasync-cancellationtoken) : `Task` `abstract` -- Checks that the inbox can be kept in the application's database at all.
