# ValidationNoticesBase

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/api/rocket.surgery.launchpad.validation.blazor.md)
- Version: `2.0.1-beta.756`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Blazor`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.5c411190f96da11015781f9228e881f95e141928/foundation/src/Validation.Blazor/ValidationNotice.cs)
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

- [AdditionalAttributes](/LaunchPad/api/rocket.surgery.launchpad.validation.blazor/validationnoticesbase/properties.md#additionalattributes) : `IReadOnlyDictionary<string, object>` `get; set` -- What else the element has: `class` replaces LaunchPad's.

## Methods

- [Dispose](/LaunchPad/api/rocket.surgery.launchpad.validation.blazor/validationnoticesbase/methods.md#dispose) -- Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
