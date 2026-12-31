# InboxRegistrationExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1522`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3794-merge.Sha.62692baa2ca1ec8fe8c93736580a3c230de85c0a/eventing/src/Foundation.Events/InboxRegistrationExtensions.cs)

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

- [TryAddInbox(IServiceCollection, string, Func<IServiceProvider, IInboxStore>)](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.foundation.events/inboxregistrationextensions/methods.md#tryaddinbox-iservicecollection-string-func-iserviceprovider-iinboxstore) : `bool` `extension` -- Adds an inbox, with an [IInboxCleaner](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.foundation.events/iinboxcleaner.md) of its own and the background service that cleans every inbox of the application.
