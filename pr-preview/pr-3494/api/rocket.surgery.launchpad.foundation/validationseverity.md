# ValidationSeverity

- Kind: `enum`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3494/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1410`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3494-merge.Sha.b8a182b4051f11deb714f36a7cc0d5a39cdac0e6/src/Foundation/Validation/ValidationSeverity.cs)

How serious a [ValidationFailure](/LaunchPad/pr-preview/pr-3494/api/rocket.surgery.launchpad.foundation/validationfailure.md) is. Only [ValidationSeverity.Error](/LaunchPad/pr-preview/pr-3494/api/rocket.surgery.launchpad.foundation/validationseverity/fields.md) makes a value invalid.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public enum ValidationSeverity
```

## Enum Members

| Name | Value | Description |
| --- | --- | --- |
| Error | 0 | The value is invalid. |
| Warning | 1 | The value is valid, and the caller should be told something about it. |
| Info | 2 | The value is valid, and there is something to say about it. |
