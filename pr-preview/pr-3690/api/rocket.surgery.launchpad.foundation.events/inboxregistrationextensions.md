# InboxRegistrationExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3690/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1507`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3690-merge.Sha.216ce7ed068585fa753f9cb2b8c7cc1e8a08f9f5/src/Foundation.Events/InboxRegistrationExtensions.cs)

Registers an inbox and what cleans it. A package that keeps inboxes in a database calls it; an application calls that package.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public static class InboxRegistrationExtensions
{
    // ...
}
```

## Methods

- [TryAddInbox(IServiceCollection, string, Func<IServiceProvider, IInboxStore>)](/LaunchPad/pr-preview/pr-3690/api/rocket.surgery.launchpad.foundation.events/inboxregistrationextensions/methods.md#tryaddinbox-iservicecollection-string-func-iserviceprovider-iinboxstore) : `bool` `extension` -- Adds an inbox, with an [IInboxCleaner](/LaunchPad/pr-preview/pr-3690/api/rocket.surgery.launchpad.foundation.events/iinboxcleaner.md) of its own and the background service that cleans every inbox of the application.
