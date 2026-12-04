# InclusiveBetweenAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation.md)
- Type: [InclusiveBetweenAttribute](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation/inclusivebetweenattribute.md)
- Kind: `Constructors`
- Members: `1`

The member must be between two constants, either of which it may equal.

<a id="constructor"></a>
<a id="constructor-object-object"></a>

## InclusiveBetweenAttribute(object, object)

- Name: `Constructor(object, object)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3384-merge.Sha.20fb23485f59717235afef62f0dc527d1e87bbe1/src/Validation/Rules/RuleAttributes.cs#L263-L273)

The member must be between two constants, either of which it may equal.

```csharp
public sealed class InclusiveBetweenAttribute
{
    public InclusiveBetweenAttribute(
        object min,
        object max)
    {
        // ...
    }
}
```

## Parameters

- `min` (`object`)
  The lower bound. A string is parsed as the member's type where that isn't a string.
- `max` (`object`)
  The upper bound.
