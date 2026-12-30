# ValidationLimitsScope

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1760`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3730-merge.Sha.7a6c757b4eaeae18096e9a0a35d2b7a6ec1a9982/foundation/src/Foundation/Validation/ValidationLimits.cs)
- Implements: `IDisposable`

The time [ValidationLimits.Begin](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.foundation/validationlimits/methods.md#begin) applies the limits for. Dispose it in the method that began them.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public sealed readonly struct ValidationLimitsScope
    : System.IDisposable
{
    // ...
}
```

## Methods

- [Dispose](/LaunchPad/pr-preview/pr-3730/api/rocket.surgery.launchpad.foundation/validationlimitsscope/methods.md#dispose) -- Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
