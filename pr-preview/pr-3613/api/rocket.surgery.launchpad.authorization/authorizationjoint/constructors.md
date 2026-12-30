# AuthorizationJoint Constructors

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.authorization.md)
- Type: [AuthorizationJoint](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.authorization/authorizationjoint.md)
- Kind: `Constructors`
- Members: `1`

Registers what [AuthorizationCheck](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.authorization/authorizationcheck.md) needs, ASP.NET Core's authorization services, and the self test that runs when the host starts. Without it every request fails. Implements the `Joints.IServiceJoint`

<a id="constructor"></a>

## AuthorizationJoint

- Name: `Constructor`

```csharp
public class AuthorizationJoint
{
    public AuthorizationJoint()
    {
        // ...
    }
}
```
