# ValidationLimits Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationLimits](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationlimits.md)
- Kind: `Constructors`
- Members: `1`

How much validating one request may cost, and how much an answer says of what is wrong with it. Change them with `services.Configure<ValidationLimits>(limits => limits.MaxFailures = 20)`; a value that makes no sense stops the application when it starts.

<a id="constructor"></a>

## ValidationLimits

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.cb15cc389be1b7cd43978a9e171744795ee126fe/foundation/src/Foundation/Validation/ValidationLimits.cs#L39-L58)

```csharp
public sealed class ValidationLimits
{
    public ValidationLimits()
    {
        // ...
    }
}
```
