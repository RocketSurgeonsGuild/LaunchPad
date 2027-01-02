# RunAsServiceIdentityAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1590`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/foundation/src/Authorization/RunAsServiceIdentityAttribute.cs)
- Inherits: `Attribute`

Names the service identity that the handler of a received event sends further requests as. Without it the handler has no caller, and whatever it sends that not everyone may send is refused.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization;

public sealed class RunAsServiceIdentityAttribute
    : System.Attribute
{
    // ...
}
```

## Remarks

It goes on the type derived from `Received<TEvent>`. The service scope of the delivery gets the identity when the check lets the event run, and it ends with that scope. A scope the handler opens itself doesn't have it.

It says nothing about who may send the event: that is up to the broker.

## Constructors

- [RunAsServiceIdentityAttribute(string, string[])](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.authorization/runasserviceidentityattribute/constructors.md#constructor-string-string) -- Names the service identity that the handler of a received event sends further requests as. Without it the handler has no caller, and whatever it sends that not everyone may send is refused.

## Properties

- [Name](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.authorization/runasserviceidentityattribute/properties.md#name) : `string` `get` -- The name of the service.
- [Scopes](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.authorization/runasserviceidentityattribute/properties.md#scopes) : `IReadOnlyList<string>` `get` -- The scopes it has.

## Examples

```csharp
[RunAsServiceIdentity("payments", "orders:write")]
public sealed record Message(PaymentSettled Event) : Received<PaymentSettled>(Event);
```
