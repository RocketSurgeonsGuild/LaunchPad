# ValidationHotChocolateJoint Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Type: [ValidationHotChocolateJoint](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation.hotchocolate/validationhotchocolatejoint.md)
- Kind: `Constructors`
- Members: `1`

Reports each failure of a request LaunchPad's validators rejected as a GraphQL `VALIDATION` error, and sends the warnings of a request that was accepted ( `Validation.ValidationNotices`) as an extension of its result. Implements the `Joints.IServiceJoint`

<a id="constructor"></a>

## ValidationHotChocolateJoint

- Name: `Constructor`

```csharp
public class ValidationHotChocolateJoint
{
    public ValidationHotChocolateJoint()
    {
        // ...
    }
}
```
