# ValidationLimits Fields

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationLimits](/LaunchPad/api/rocket.surgery.launchpad.foundation/validationlimits.md)
- Kind: `Fields`
- Members: `1`

How much validating one request may cost, and how much an answer says of what is wrong with it. Change them with `services.Configure<ValidationLimits>(limits => limits.MaxFailures = 20)`; a value that makes no sense stops the application when it starts.

<a id="morefailures"></a>

## MoreFailures

- Name: `MoreFailures`
- Modifiers: `static` `const`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.ae30436d5c5fae118a52ff70eb30877f431860ff/foundation/src/Foundation/Validation/ValidationLimits.cs)

The code of the entry that ends a list that was cut. An [IValidationMessageProvider](/LaunchPad/api/rocket.surgery.launchpad.foundation/ivalidationmessageprovider.md) can replace its message.

```csharp
public const static string MoreFailures
```
