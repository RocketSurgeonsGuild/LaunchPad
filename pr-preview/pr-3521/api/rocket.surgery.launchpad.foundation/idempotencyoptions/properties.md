# IdempotencyOptions Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3521/api/rocket.surgery.launchpad.foundation.md)
- Type: [IdempotencyOptions](/LaunchPad/pr-preview/pr-3521/api/rocket.surgery.launchpad.foundation/idempotencyoptions.md)
- Kind: `Properties`
- Members: `1`

How the idempotency behavior keeps the responses it stores. Change them with `services.Configure<IdempotencyOptions>(options => options.Expiration = TimeSpan.FromHours(1))`.

<a id="expiration"></a>

## Expiration

- Name: `Expiration`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3521-merge.Sha.c2704d1143a201c60db95a7a861b034170deb686/src/Foundation/Idempotency/IdempotencyOptions.cs)

How long a stored response is kept: 24 hours unless the application says otherwise.

```csharp
public TimeSpan Expiration { get; set; }
```
