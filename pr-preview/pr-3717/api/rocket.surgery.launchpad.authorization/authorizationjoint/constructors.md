# AuthorizationJoint Constructors

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.authorization.md)
- Type: [AuthorizationJoint](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.authorization/authorizationjoint.md)
- Kind: `Constructors`
- Members: `1`

Registers what [AuthorizationCheck](/LaunchPad/pr-preview/pr-3717/api/rocket.surgery.launchpad.authorization/authorizationcheck.md) needs, ASP.NET Core's authorization services, the `Foundation.IIdempotencyScope` that keeps the stored answers of callers apart, and the self test that runs when the host starts. Without it every request fails. Implements the `Joints.IServiceJoint`

<a id="constructor"></a>

## AuthorizationJoint

- Name: `Constructor`

```csharp
public sealed class AuthorizationJoint
{
    public AuthorizationJoint()
    {
        // ...
    }
}
```
