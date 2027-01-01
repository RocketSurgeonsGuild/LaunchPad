# IInboxCleaner

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers.md)
- Version: `2.0.1-pr.1598`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events.Consumers/IInboxCleaner.cs)

Deletes from one inbox the events that were handled longer ago than [InboxOptions.Retention](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers/inboxoptions/properties.md#retention). LaunchPad registers one for each inbox, which the background service calls unless [InboxOptions.CleanInBackground](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers/inboxoptions/properties.md#cleaninbackground) is off, or the timer of an Azure Functions application in its place.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IInboxCleaner
{
    // ...
}
```

## Properties

- [Inbox](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers/iinboxcleaner/properties.md#inbox) : `string` `abstract` `get` -- The inbox's name.

## Methods

- [CleanAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers/iinboxcleaner/methods.md#cleanasync-cancellationtoken) : `Task` `abstract` -- Deletes every event that is too old.
- [VerifyAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.consumers/iinboxcleaner/methods.md#verifyasync-cancellationtoken) : `Task` `abstract` -- Checks that the inbox can be kept in the application's database at all.
