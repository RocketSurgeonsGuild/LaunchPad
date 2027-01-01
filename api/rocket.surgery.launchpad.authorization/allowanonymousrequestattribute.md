# AllowAnonymousRequestAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-beta.749`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.920067257ee03ea23d62e7319e0ebbb3a8538da1/foundation/src/Authorization/AllowAnonymousRequestAttribute.cs)
- Inherits: `Attribute`

Anyone may send the request, signed in or not.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public sealed class AllowAnonymousRequestAttribute
    : System.Attribute
{
    // ...
}
```

## Remarks

It isn't inherited: each open request says so itself, or a new request could be open because of a base class nobody looked at. Beside an access rule, on the request or on a base class, it is ignored.

It opens the request and no endpoint: a fallback policy, or `RequireAuthorization()` on a group, still holds.

## Constructors

- [AllowAnonymousRequestAttribute](/LaunchPad/api/rocket.surgery.launchpad.authorization/allowanonymousrequestattribute/constructors.md#constructor)
