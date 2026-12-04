# ValidationSink Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/api/rocket.surgery.launchpad.validation.md)
- Type: [ValidationSink](/LaunchPad/api/rocket.surgery.launchpad.validation/validationsink.md)
- Kind: `Constructors`
- Members: `1`

Collects the failures of one validation. The generated validators and their rule methods write to it; an application has no use for it unless it writes a validator by hand.

<a id="constructor"></a>
<a id="constructor-ivalidationmessageprovider"></a>

## ValidationSink(IValidationMessageProvider?)

- Name: `Constructor(IValidationMessageProvider?)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.aadfd48c6fb105433e39a9a70bacea06bc9cb851/src/Validation/ValidationSink.cs#L22)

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

- `messages` ([IValidationMessageProvider?](/LaunchPad/api/rocket.surgery.launchpad.validation/ivalidationmessageprovider.md)) `optional`
  What replaces the rules' messages, if anything does.

## Remarks

A mutable struct: pass it by `ref`.
