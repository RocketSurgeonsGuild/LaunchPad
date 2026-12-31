# ValidationNoticesBase

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/pr-preview/pr-3800/api/rocket.surgery.launchpad.validation.blazor.md)
- Version: `2.0.1-pr.1686`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Blazor`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3800-merge.Sha.79069aa145b9dfd492e76a9009400011f17b10a1/foundation/src/Validation.Blazor/ValidationNotice.cs)
- Inherits: `ComponentBase`
- Implements: `IDisposable`

Draws again when the validation of the surrounding form has something new to say.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation.Blazor;

public abstract class ValidationNoticesBase
    : Microsoft.AspNetCore.Components.ComponentBase,
      System.IDisposable
{
    // ...
}
```

## Properties

- [AdditionalAttributes](/LaunchPad/pr-preview/pr-3800/api/rocket.surgery.launchpad.validation.blazor/validationnoticesbase/properties.md#additionalattributes) : `IReadOnlyDictionary<string, object>` `get; set` -- What else the element has: `class` replaces LaunchPad's.

## Methods

- [Dispose](/LaunchPad/pr-preview/pr-3800/api/rocket.surgery.launchpad.validation.blazor/validationnoticesbase/methods.md#dispose) -- Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
