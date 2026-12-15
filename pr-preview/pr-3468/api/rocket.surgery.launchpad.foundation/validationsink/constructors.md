# ValidationSink Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3468/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationSink](/LaunchPad/pr-preview/pr-3468/api/rocket.surgery.launchpad.foundation/validationsink.md)
- Kind: `Constructors`
- Members: `1`

Collects the failures of one validation. The generated validators and their rule methods write to it; an application has no use for it unless it writes a validator by hand.

<a id="constructor"></a>
<a id="constructor-ivalidationmessageprovider"></a>

## ValidationSink(IValidationMessageProvider?)

- Name: `Constructor(IValidationMessageProvider?)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3468-merge.Sha.7491487df38311b62f4d6f77aa087442afd12d50/src/Foundation/Validation/ValidationSink.cs#L22)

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

- `messages` ([IValidationMessageProvider?](/LaunchPad/pr-preview/pr-3468/api/rocket.surgery.launchpad.foundation/ivalidationmessageprovider.md)) `optional`
  What replaces the rules' messages, if anything does.

## Remarks

A mutable struct: pass it by `ref`.
