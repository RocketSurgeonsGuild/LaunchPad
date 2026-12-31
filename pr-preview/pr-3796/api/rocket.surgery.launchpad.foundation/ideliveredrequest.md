# IDeliveredRequest

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1522`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3796-merge.Sha.f00a50cf820ceb5e7d1d3c77b38f2323a7174728/foundation/src/Foundation/IDeliveredRequest.cs)

Marks a mediator request that only LaunchPad itself delivers, such as an event the application receives from a broker. Nobody asked for it, so it states no access rule. With `Rocket.Surgery.LaunchPad.Authorization` it runs only where [IDeliveries](/LaunchPad/pr-preview/pr-3796/api/rocket.surgery.launchpad.foundation/ideliveries.md) says that this very object was delivered in the service scope it is sent in, and is refused when anything else sends it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public interface IDeliveredRequest
{
    // ...
}
```
