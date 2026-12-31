# IdempotencyOptions Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3786/api/rocket.surgery.launchpad.foundation.md)
- Type: [IdempotencyOptions](/LaunchPad/pr-preview/pr-3786/api/rocket.surgery.launchpad.foundation/idempotencyoptions.md)
- Kind: `Constructors`
- Members: `1`

How long the idempotency behavior keeps a key. Change it with `services.Configure<IdempotencyOptions>(options => options.Expiration = TimeSpan.FromHours(1))`; a value that makes no sense stops the application when it starts.

<a id="constructor"></a>

## IdempotencyOptions

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3786-merge.Sha.5d5fe808f0b1132ef067cefdf381cdebabfd5cc0/foundation/src/Foundation/Idempotency/IdempotencyOptions.cs#L15-L22)

```csharp
public sealed class IdempotencyOptions
{
    public IdempotencyOptions()
    {
        // ...
    }
}
```
