# ValidationMessage

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1337`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3392-merge.Sha.cdf7b38a8a5268222af9d9133cfcf0fd08e96fd0/src/Foundation/Validation/ValidationMessage.cs)

Fills in the placeholders of a message template: `{Name}`, `{Value}` and a rule's own, each with an optional format ( `{Value:C}`). `{{` and `}}` are literal braces, and a placeholder with no value is left as it is written.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public static class ValidationMessage
{
    // ...
}
```

## Methods

- [Format(string, ReadOnlySpan<KeyValuePair<string, object?>>)](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.foundation/validationmessage/methods.md#format-string-readonlyspan-keyvaluepair-string-object) : `string` `static` -- Fills in a template.
