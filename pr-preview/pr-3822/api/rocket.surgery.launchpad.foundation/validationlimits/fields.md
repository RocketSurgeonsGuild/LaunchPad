# ValidationLimits Fields

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationLimits](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.foundation/validationlimits.md)
- Kind: `Fields`
- Members: `1`

How much validating one request may cost, and how much an answer says of what is wrong with it. Change them with `services.Configure<ValidationLimits>(limits => limits.MaxFailures = 20)`; a value that makes no sense stops the application when it starts.

<a id="morefailures"></a>

## MoreFailures

- Name: `MoreFailures`
- Modifiers: `static` `const`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3822-merge.Sha.e1b0382b3c2a949a595a9651377586c9d44e6118/foundation/src/Foundation/Validation/ValidationLimits.cs)

The code of the entry that ends a list that was cut. An [IValidationMessageProvider](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.foundation/ivalidationmessageprovider.md) can replace its message.

```csharp
public const static string MoreFailures
```
