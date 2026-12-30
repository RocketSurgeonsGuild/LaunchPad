# OutboxRegistrationExtensions Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [OutboxRegistrationExtensions](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outboxregistrationextensions.md)
- Kind: `Methods`
- Members: `2`

Registers an outbox and what sends it. A package that keeps outboxes in a database calls it; an application calls that package.

<a id="tryaddoutbox"></a>
<a id="tryaddoutbox-iservicecollection-string-func-iserviceprovider-ioutboxstore"></a>

## TryAddOutbox(IServiceCollection, string, Func<IServiceProvider, IOutboxStore>)

- Name: `TryAddOutbox(IServiceCollection, string, Func<IServiceProvider, IOutboxStore>)`
- Modifiers: `extension`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.a1110c9f309fbc5b75fd0906530607ab80faab9c/eventing/src/Foundation.Events/OutboxRegistrationExtensions.cs#L27-L48)

Adds an outbox, with an [IOutboxSender](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/ioutboxsender.md) of its own and the background service that sends every outbox of the application.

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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.a1110c9f309fbc5b75fd0906530607ab80faab9c/eventing/src/Foundation.Events/OutboxRegistrationExtensions.cs#L61-L68)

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
  The outbox's name, as [OutboxRegistrationExtensions.TryAddOutbox(IServiceCollection, string, Func<IServiceProvider, IOutboxStore>)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outboxregistrationextensions/methods.md#tryaddoutbox-iservicecollection-string-func-iserviceprovider-ioutboxstore) got it.
- `route` ([OutboxRoute](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.events/outboxroute.md))
  The event host and the event.
- `sender` (`Func<IServiceProvider, IEventSender>`)
  Makes what sends the event. It is called once.

## Returns

`bool` -- Whether the event is new; false when the outbox has it already, and nothing was changed.
