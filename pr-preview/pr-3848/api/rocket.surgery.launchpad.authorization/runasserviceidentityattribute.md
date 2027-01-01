# RunAsServiceIdentityAttribute

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1597`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/foundation/src/Authorization/RunAsServiceIdentityAttribute.cs)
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

- [RunAsServiceIdentityAttribute(string, string[])](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.authorization/runasserviceidentityattribute/constructors.md#constructor-string-string) -- Names the service identity that the handler of a received event sends further requests as. Without it the handler has no caller, and whatever it sends that not everyone may send is refused.

## Properties

- [Name](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.authorization/runasserviceidentityattribute/properties.md#name) : `string` `get` -- The name of the service.
- [Scopes](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.authorization/runasserviceidentityattribute/properties.md#scopes) : `IReadOnlyList<string>` `get` -- The scopes it has.

## Examples

```csharp
[RunAsServiceIdentity("payments", "orders:write")]
public sealed record Message(PaymentSettled Event) : Received<PaymentSettled>(Event);
```
