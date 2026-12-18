# ValidationSeverity

- Kind: `enum`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3483/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1401`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3483-merge.Sha.47788e1dc7f9c4affb3c5e09fdfa182aa9fa2d70/src/Foundation/Validation/ValidationSeverity.cs)

How serious a [ValidationFailure](/LaunchPad/pr-preview/pr-3483/api/rocket.surgery.launchpad.foundation/validationfailure.md) is. Only [ValidationSeverity.Error](/LaunchPad/pr-preview/pr-3483/api/rocket.surgery.launchpad.foundation/validationseverity/fields.md) makes a value invalid.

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
