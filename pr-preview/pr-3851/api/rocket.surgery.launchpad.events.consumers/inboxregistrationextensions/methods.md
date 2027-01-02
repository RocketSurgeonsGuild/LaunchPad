# InboxRegistrationExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers.md)
- Type: [InboxRegistrationExtensions](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers/inboxregistrationextensions.md)
- Kind: `Methods`
- Members: `2`

Registers an inbox and what cleans it. A package that keeps inboxes in a database calls it; an application calls that package.

<a id="removeinboxbackgroundservices"></a>
<a id="removeinboxbackgroundservices-iservicecollection"></a>

## RemoveInboxBackgroundServices(IServiceCollection)

- Name: `RemoveInboxBackgroundServices(IServiceCollection)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3851-merge.Sha.226f54c1c0a42358722f3da7bcb37220b212a947/eventing/src/Events.Consumers/InboxRegistrationExtensions.cs#L57-L62)

Leaves the background services that clean and measure the inboxes out of the application, also for an inbox that is added later: for a place to run that stops an application while it has nothing to do, such as Azure Functions. Something else has to call [IInboxCleaner.CleanAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers/iinboxcleaner/methods.md#cleanasync-cancellationtoken) there, or the inboxes grow, and [IInboxMonitor.MeasureAsync(TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers/iinboxmonitor/methods.md#measureasync-timespan-cancellationtoken), or they have no metrics.

```csharp
public static class InboxRegistrationExtensions
{
    public static IServiceCollection RemoveInboxBackgroundServices(
        this IServiceCollection services)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceCollection`)
  The service collection.

## Returns

`IServiceCollection` -- The service collection.

<a id="tryaddinbox"></a>
<a id="tryaddinbox-iservicecollection-string-func-iserviceprovider-iinboxstore"></a>

## TryAddInbox(IServiceCollection, string, Func<IServiceProvider, IInboxStore>)

- Name: `TryAddInbox(IServiceCollection, string, Func<IServiceProvider, IInboxStore>)`
- Modifiers: `extension`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3851-merge.Sha.226f54c1c0a42358722f3da7bcb37220b212a947/eventing/src/Events.Consumers/InboxRegistrationExtensions.cs#L27-L45)

Adds an inbox, with an [IInboxCleaner](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers/iinboxcleaner.md) of its own and the background services that clean and measure every inbox of the application, unless [InboxRegistrationExtensions.RemoveInboxBackgroundServices(IServiceCollection)](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.events.consumers/inboxregistrationextensions/methods.md#removeinboxbackgroundservices-iservicecollection) was called.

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
