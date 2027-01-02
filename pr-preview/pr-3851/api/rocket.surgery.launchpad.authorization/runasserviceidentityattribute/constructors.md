# RunAsServiceIdentityAttribute Constructors

- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.authorization.md)
- Type: [RunAsServiceIdentityAttribute](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.authorization/runasserviceidentityattribute.md)
- Kind: `Constructors`
- Members: `1`

Names the service identity that the handler of a received event sends further requests as. Without it the handler has no caller, and whatever it sends that not everyone may send is refused.

<a id="constructor"></a>
<a id="constructor-string-string"></a>

## RunAsServiceIdentityAttribute(string, string[])

- Name: `Constructor(string, string[])`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3851-merge.Sha.226f54c1c0a42358722f3da7bcb37220b212a947/foundation/src/Authorization/RunAsServiceIdentityAttribute.cs#L25-L37)

Names the service identity that the handler of a received event sends further requests as. Without it the handler has no caller, and whatever it sends that not everyone may send is refused.

```csharp
public sealed class RunAsServiceIdentityAttribute
{
    public RunAsServiceIdentityAttribute(
        string name,
        params string[] scopes)
    {
        // ...
    }
}
```

## Parameters

- `name` (`string`)
  The name of the service, which the log shows as `service:{name}`.
- `scopes` (`string[]`)
  The scopes it has. Without any it may send what asks for a signed-in caller only.

## Exceptions

- `ArgumentException` -- The name is blank, or a scope is blank or has white space in it.

## Remarks

It goes on the type derived from `Received<TEvent>`. The service scope of the delivery gets the identity when the check lets the event run, and it ends with that scope. A scope the handler opens itself doesn't have it.

It says nothing about who may send the event: that is up to the broker.

## Examples

```csharp
[RunAsServiceIdentity("payments", "orders:write")]
public sealed record Message(PaymentSettled Event) : Received<PaymentSettled>(Event);
```
