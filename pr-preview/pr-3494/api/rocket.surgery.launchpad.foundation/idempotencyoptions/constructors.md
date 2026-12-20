# IdempotencyOptions Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3494/api/rocket.surgery.launchpad.foundation.md)
- Type: [IdempotencyOptions](/LaunchPad/pr-preview/pr-3494/api/rocket.surgery.launchpad.foundation/idempotencyoptions.md)
- Kind: `Constructors`
- Members: `1`

How the idempotency behavior keeps the responses it stores. Change them with `services.Configure<IdempotencyOptions>(options => options.Expiration = TimeSpan.FromHours(1))`.

<a id="constructor"></a>

## IdempotencyOptions

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3494-merge.Sha.b8a182b4051f11deb714f36a7cc0d5a39cdac0e6/src/Foundation/Idempotency/IdempotencyOptions.cs#L11)

```csharp
public sealed class IdempotencyOptions
{
    public IdempotencyOptions()
    {
        // ...
    }
}
```
