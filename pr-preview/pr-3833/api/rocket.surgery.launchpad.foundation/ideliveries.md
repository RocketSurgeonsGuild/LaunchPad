# IDeliveries

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3833/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1575`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3833-merge.Sha.f9f328a32093f2d7541f02a3c89d24434b1da161/foundation/src/Foundation/IDeliveries.cs)

Says what was delivered in a service scope. The package that delivers a request registers it as a scoped service, opens a scope for each delivery and puts the one request it is about to send in it. How it does that is internal to that package, or anything could claim to be a delivery.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public interface IDeliveries
{
    // ...
}
```

## Remarks

The request is compared by reference: one that is only equal, a copy made with `with`, and the same request in another service scope were not delivered. Without a registration nothing was. Whatever is delivered can be sent more than once in its scope.

## Properties

- [Delivered](/LaunchPad/pr-preview/pr-3833/api/rocket.surgery.launchpad.foundation/ideliveries/properties.md#delivered) : [IDeliveredRequest?](/LaunchPad/pr-preview/pr-3833/api/rocket.surgery.launchpad.foundation/ideliveredrequest.md) `abstract` `get` -- The request that was delivered in this service scope, or null when there is none.
