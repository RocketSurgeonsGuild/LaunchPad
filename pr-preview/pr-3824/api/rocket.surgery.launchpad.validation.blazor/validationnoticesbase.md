# ValidationNoticesBase

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation.Blazor](/LaunchPad/pr-preview/pr-3824/api/rocket.surgery.launchpad.validation.blazor.md)
- Version: `2.0.1-pr.1551`
- Namespace: `Rocket.Surgery.LaunchPad.Validation.Blazor`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3824-merge.Sha.cc3ffe286a54a8f5c29f170cbd2adbd730f9244c/foundation/src/Validation.Blazor/ValidationNotice.cs)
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

- [AdditionalAttributes](/LaunchPad/pr-preview/pr-3824/api/rocket.surgery.launchpad.validation.blazor/validationnoticesbase/properties.md#additionalattributes) : `IReadOnlyDictionary<string, object>` `get; set` -- What else the element has: `class` replaces LaunchPad's.

## Methods

- [Dispose](/LaunchPad/pr-preview/pr-3824/api/rocket.surgery.launchpad.validation.blazor/validationnoticesbase/methods.md#dispose) -- Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
