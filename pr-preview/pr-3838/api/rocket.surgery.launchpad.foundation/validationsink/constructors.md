# ValidationSink Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationSink](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/validationsink.md)
- Kind: `Constructors`
- Members: `1`

Collects the failures of one validation. The generated validators and their rule methods write to it; an application has no use for it unless it writes a validator by hand.

<a id="constructor"></a>
<a id="constructor-ivalidationmessageprovider"></a>

## ValidationSink(IValidationMessageProvider?)

- Name: `Constructor(IValidationMessageProvider?)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.f310ffcdba6310a330cd32ab064d8e711b2ecdd5/foundation/src/Foundation/Validation/ValidationSink.cs#L23-L24)

Collects the failures of one validation. The generated validators and their rule methods write to it; an application has no use for it unless it writes a validator by hand.

```csharp
public struct ValidationSink
{
    public ValidationSink(
        IValidationMessageProvider? messages = null)
    {
        // ...
    }
}
```

## Parameters

- `messages` ([IValidationMessageProvider?](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/ivalidationmessageprovider.md)) `optional`
  What replaces the rules' messages, if anything does.

## Remarks

A mutable struct: pass it by `ref`.
