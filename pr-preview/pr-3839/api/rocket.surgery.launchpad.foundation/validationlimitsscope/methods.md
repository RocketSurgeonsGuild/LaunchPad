# ValidationLimitsScope Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationLimitsScope](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.foundation/validationlimitsscope.md)
- Kind: `Methods`
- Members: `1`

The time [ValidationLimits.Begin](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.foundation/validationlimits/methods.md#begin) applies the limits for. Dispose it in the method that began them.

<a id="dispose"></a>

## Dispose

- Name: `Dispose`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3839-merge.Sha.2c498e497189b9cf0bd45bf40ba0b5870d4008b7/foundation/src/Foundation/Validation/ValidationLimits.cs#L211)

Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.

```csharp
public struct ValidationLimitsScope
{
    public void Dispose()
    {
        // ...
    }
}
```
