# ValidationHotChocolateJoint Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation.HotChocolate](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.validation.hotchocolate.md)
- Type: [ValidationHotChocolateJoint](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.validation.hotchocolate/validationhotchocolatejoint.md)
- Kind: `Constructors`
- Members: `1`

Reports a request LaunchPad's validators rejected as one GraphQL error with all of its failures, and sends the warnings of a request, accepted or not ( `Validation.ValidationNotices`), as an extension of its result. Implements the `Joints.IServiceJoint`

<a id="constructor"></a>

## ValidationHotChocolateJoint

- Name: `Constructor`

```csharp
public sealed class ValidationHotChocolateJoint
{
    public ValidationHotChocolateJoint()
    {
        // ...
    }
}
```
