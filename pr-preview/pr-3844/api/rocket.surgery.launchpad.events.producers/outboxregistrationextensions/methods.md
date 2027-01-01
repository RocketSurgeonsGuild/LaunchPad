# OutboxRegistrationExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers.md)
- Type: [OutboxRegistrationExtensions](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxregistrationextensions.md)
- Kind: `Methods`
- Members: `3`

Registers an outbox and what sends it. A package that keeps outboxes in a database calls it; an application calls that package.

<a id="removeoutboxbackgroundservices"></a>
<a id="removeoutboxbackgroundservices-iservicecollection"></a>

## RemoveOutboxBackgroundServices(IServiceCollection)

- Name: `RemoveOutboxBackgroundServices(IServiceCollection)`
- Modifiers: `extension`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.94a9bb09c6bccdaf062caa1d0e476c78e714ee74/eventing/src/Events.Producers/OutboxRegistrationExtensions.cs#L107-L112)

Leaves the background services that send and measure the outboxes out of the application, also for an outbox that is added later: for a place to run that stops an application while it has nothing to do, such as Azure Functions. Something else has to call [IOutboxSender.SendAllAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxsender/methods.md#sendallasync-cancellationtoken) there, or nothing is sent, and [IOutboxMonitor.MeasureAsync(TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxmonitor/methods.md#measureasync-timespan-cancellationtoken), or the outboxes have no metrics. The settings of an outbox are then checked when it is sent for the first time.

```csharp
public static class OutboxRegistrationExtensions
{
    public static IServiceCollection RemoveOutboxBackgroundServices(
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

<a id="tryaddoutbox"></a>
<a id="tryaddoutbox-iservicecollection-string-func-iserviceprovider-ioutboxstore"></a>

## TryAddOutbox(IServiceCollection, string, Func<IServiceProvider, IOutboxStore>)

- Name: `TryAddOutbox(IServiceCollection, string, Func<IServiceProvider, IOutboxStore>)`
- Modifiers: `extension`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.94a9bb09c6bccdaf062caa1d0e476c78e714ee74/eventing/src/Events.Producers/OutboxRegistrationExtensions.cs#L29-L74)

Adds an outbox, with an [IOutboxSender](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/ioutboxsender.md), an [IRefusedEvents](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/irefusedevents.md) and a health check of its own, and the background services that send and measure every outbox of the application, unless [OutboxRegistrationExtensions.RemoveOutboxBackgroundServices(IServiceCollection)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxregistrationextensions/methods.md#removeoutboxbackgroundservices-iservicecollection) was called.

```csharp
public static class OutboxRegistrationExtensions
{
    public static bool TryAddOutbox(
        this IServiceCollection services,
        string outbox,
        Func<IServiceProvider, IOutboxStore> store)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceCollection`)
  The service collection.
- `outbox` (`string`)
  The outbox's name, which no other outbox of the application may have.
- `store` (`Func<IServiceProvider, IOutboxStore>`)
  Makes the store of the outbox. It is called once.

## Returns

`bool` -- Whether the outbox is new; false when the application has it already, and nothing was changed.

<a id="tryaddoutboxroute"></a>
<a id="tryaddoutboxroute-iservicecollection-string-outboxroute-func-iserviceprovider-ieventsender"></a>

## TryAddOutboxRoute(IServiceCollection, string, OutboxRoute, Func<IServiceProvider, IEventSender>)

- Name: `TryAddOutboxRoute(IServiceCollection, string, OutboxRoute, Func<IServiceProvider, IEventSender>)`
- Modifiers: `extension`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.94a9bb09c6bccdaf062caa1d0e476c78e714ee74/eventing/src/Events.Producers/OutboxRegistrationExtensions.cs#L87-L94)

Says what sends an event that is kept in an outbox.

```csharp
public static class OutboxRegistrationExtensions
{
    public static bool TryAddOutboxRoute(
        this IServiceCollection services,
        string outbox,
        OutboxRoute route,
        Func<IServiceProvider, IEventSender> sender)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceCollection`)
  The service collection.
- `outbox` (`string`)
  The outbox's name, as [OutboxRegistrationExtensions.TryAddOutbox(IServiceCollection, string, Func<IServiceProvider, IOutboxStore>)](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxregistrationextensions/methods.md#tryaddoutbox-iservicecollection-string-func-iserviceprovider-ioutboxstore) got it.
- `route` ([OutboxRoute](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.producers/outboxroute.md))
  The event host and the event.
- `sender` (`Func<IServiceProvider, IEventSender>`)
  Makes what sends the event. It is called once.

## Returns

`bool` -- Whether the event is new; false when the outbox has it already, and nothing was changed.
