# ValidationMessage

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1789`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.2b6b905e19e8fce8467d4d6945cf395cfbeb2c35/foundation/src/Foundation/Validation/ValidationMessage.cs)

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

- [Format(string, ReadOnlySpan<KeyValuePair<string, object?>>)](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.foundation/validationmessage/methods.md#format-string-readonlyspan-keyvaluepair-string-object) : `string` `static` -- Fills in a template.
