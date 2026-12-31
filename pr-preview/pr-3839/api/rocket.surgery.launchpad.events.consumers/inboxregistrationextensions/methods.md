# InboxRegistrationExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [InboxRegistrationExtensions](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.events.consumers/inboxregistrationextensions.md)
- Kind: `Methods`
- Members: `1`

Registers an inbox and what cleans it. A package that keeps inboxes in a database calls it; an application calls that package.

<a id="tryaddinbox"></a>
<a id="tryaddinbox-iservicecollection-string-func-iserviceprovider-iinboxstore"></a>

## TryAddInbox(IServiceCollection, string, Func<IServiceProvider, IInboxStore>)

- Name: `TryAddInbox(IServiceCollection, string, Func<IServiceProvider, IInboxStore>)`
- Modifiers: `extension`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3839-merge.Sha.6b77d1917ac0d0c07787619dbfbc1a1e39da2d2b/eventing/src/Events.Consumers/InboxRegistrationExtensions.cs#L26-L38)

Adds an inbox, with an `Events.IInboxCleaner` of its own and the background service that cleans every inbox of the application.

```csharp
public static class InboxRegistrationExtensions
{
    public static bool TryAddInbox(
        this IServiceCollection services,
        string inbox,
        Func<IServiceProvider, IInboxStore> store)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceCollection`)
  The service collection.
- `inbox` (`string`)
  The inbox's name, which no other inbox of the application may have.
- `store` (`Func<IServiceProvider, IInboxStore>`)
  Makes the store of the inbox. It is called once.

## Returns

`bool` -- Whether the inbox is new; false when the application has it already, and nothing was changed.
