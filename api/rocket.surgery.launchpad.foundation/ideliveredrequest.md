# IDeliveredRequest

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.670`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.874f8ab4c24c3dd1e209caa1d859b1fe1d0f4a15/src/Foundation/IDeliveredRequest.cs)

Marks a mediator request that only LaunchPad itself delivers, such as an event the application receives from a broker. Nobody asked for it, so it states no access rule. With `Rocket.Surgery.LaunchPad.Authorization` it runs only where [IDeliveries](/LaunchPad/api/rocket.surgery.launchpad.foundation/ideliveries.md) says that this very object was delivered in the service scope it is sent in, and is refused when anything else sends it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public interface IDeliveredRequest
{
    // ...
}
```
