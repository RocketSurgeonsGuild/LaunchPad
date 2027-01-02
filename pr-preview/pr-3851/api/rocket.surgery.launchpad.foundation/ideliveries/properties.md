# IDeliveries Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.foundation.md)
- Type: [IDeliveries](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.foundation/ideliveries.md)
- Kind: `Properties`
- Members: `1`

Says what was delivered in a service scope. The package that delivers a request registers it as a scoped service, opens a scope for each delivery and puts the one request it is about to send in it. How it does that is internal to that package, or anything could claim to be a delivery.

<a id="delivered"></a>

## Delivered

- Name: `Delivered`
- Modifiers: `abstract` `nullable` `get`
- Returns: [IDeliveredRequest?](/LaunchPad/pr-preview/pr-3851/api/rocket.surgery.launchpad.foundation/ideliveredrequest.md)

The request that was delivered in this service scope, or null when there is none.

```csharp
public abstract IDeliveredRequest? Delivered { get; }
```
