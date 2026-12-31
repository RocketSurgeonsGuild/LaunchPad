# IdempotencyStoreCheck Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.foundation.md)
- Type: [IdempotencyStoreCheck](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.foundation/idempotencystorecheck.md)
- Kind: `Methods`
- Members: `1`

Says in the log, when the application starts, that it has requests with an idempotency key and no [IIdempotencyStore](/LaunchPad/pr-preview/pr-3835/api/rocket.surgery.launchpad.foundation/iidempotencystore.md), so that a request sent again runs again. LaunchPad registers it in each Keryx host.

<a id="register"></a>
<a id="register-iservicecollection"></a>

## Register(IServiceCollection)

- Name: `Register(IServiceCollection)`
- Modifiers: `static`
- Returns: `IServiceCollection`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3835-merge.Sha.afdea995bfa47550e44fe847a05862ce341c3465/foundation/src/Foundation/Idempotency/IdempotencyStoreCheck.cs#L22-L23)

Has the application check it when it starts.

```csharp
public static class IdempotencyStoreCheck
{
    public static IServiceCollection Register(
        IServiceCollection services)
    {
        // ...
    }
}
```

## Parameters

- `services` (`IServiceCollection`)
  The services, which are read when the application starts, with all it registered by then.

## Returns

`IServiceCollection` -- The services.
