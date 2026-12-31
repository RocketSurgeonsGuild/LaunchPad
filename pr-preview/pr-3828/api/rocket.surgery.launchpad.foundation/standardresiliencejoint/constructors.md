# StandardResilienceJoint Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3828/api/rocket.surgery.launchpad.foundation.md)
- Type: [StandardResilienceJoint](/LaunchPad/pr-preview/pr-3828/api/rocket.surgery.launchpad.foundation/standardresiliencejoint.md)
- Kind: `Constructors`
- Members: `1`

A joint that adds the standard resilience handler to every `Http.HttpClient` the application creates. It retries only requests whose method is safe to send twice, unless [LaunchPadHttpClientOptions](/LaunchPad/pr-preview/pr-3828/api/rocket.surgery.launchpad.foundation/launchpadhttpclientoptions.md) says otherwise.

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
