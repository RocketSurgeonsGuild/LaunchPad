# IDeliveredRequest

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1597`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/foundation/src/Foundation/IDeliveredRequest.cs)

Marks a mediator request that only LaunchPad itself delivers, such as an event the application receives from a broker. Nobody asked for it, so it states no access rule. With `Rocket.Surgery.LaunchPad.Authorization` it runs only where [IDeliveries](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation/ideliveries.md) says that this very object was delivered in the service scope it is sent in, and is refused when anything else sends it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public interface IDeliveredRequest
{
    // ...
}
```
