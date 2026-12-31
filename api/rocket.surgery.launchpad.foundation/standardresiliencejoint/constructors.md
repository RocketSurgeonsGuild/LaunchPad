# StandardResilienceJoint Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [StandardResilienceJoint](/LaunchPad/api/rocket.surgery.launchpad.foundation/standardresiliencejoint.md)
- Kind: `Constructors`
- Members: `1`

A joint that adds the standard resilience handler to every `Http.HttpClient` the application creates. It retries only requests whose method is safe to send twice, unless [LaunchPadHttpClientOptions](/LaunchPad/api/rocket.surgery.launchpad.foundation/launchpadhttpclientoptions.md) says otherwise.

<a id="constructor"></a>

## StandardResilienceJoint

- Name: `Constructor`

```csharp
public sealed class StandardResilienceJoint
{
    public StandardResilienceJoint()
    {
        // ...
    }
}
```
