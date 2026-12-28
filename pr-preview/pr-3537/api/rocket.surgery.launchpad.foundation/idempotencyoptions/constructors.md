# IdempotencyOptions Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.foundation.md)
- Type: [IdempotencyOptions](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.foundation/idempotencyoptions.md)
- Kind: `Constructors`
- Members: `1`

How the idempotency behavior keeps the responses it stores. Change them with `services.Configure<IdempotencyOptions>(options => options.Expiration = TimeSpan.FromHours(1))`.

<a id="constructor"></a>

## IdempotencyOptions

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.c5e24821db863a0ba0e633b537e00bbe493df21a/src/Foundation/Idempotency/IdempotencyOptions.cs#L11)

```csharp
public sealed class IdempotencyOptions
{
    public IdempotencyOptions()
    {
        // ...
    }
}
```
