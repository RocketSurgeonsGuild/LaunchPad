# AllowAnonymousRequestAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1601`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3729-merge.Sha.6a1b86735d6a5aa9a50f969d018ff14d479c46b4/foundation/src/Authorization/AllowAnonymousRequestAttribute.cs)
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

- [AllowAnonymousRequestAttribute](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.authorization/allowanonymousrequestattribute/constructors.md#constructor)
