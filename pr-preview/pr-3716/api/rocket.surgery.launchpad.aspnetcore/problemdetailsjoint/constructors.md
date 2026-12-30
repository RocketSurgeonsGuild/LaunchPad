# ProblemDetailsJoint Constructors

- Package: [Rocket.Surgery.LaunchPad.AspNetCore](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.aspnetcore.md)
- Type: [ProblemDetailsJoint](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.aspnetcore/problemdetailsjoint.md)
- Kind: `Constructors`
- Members: `1`

Registers problem details, and answers the LaunchPad exceptions the exception handler catches with their status and what they say. Rocket.Surgery.LaunchPad.AspNetCore.Mvc also fills in their title and type from MVC's client error mapping. Implements the `Joints.IServiceJoint`

<a id="constructor"></a>

## ProblemDetailsJoint

- Name: `Constructor`

```csharp
public sealed class ProblemDetailsJoint
{
    public ProblemDetailsJoint()
    {
        // ...
    }
}
```
