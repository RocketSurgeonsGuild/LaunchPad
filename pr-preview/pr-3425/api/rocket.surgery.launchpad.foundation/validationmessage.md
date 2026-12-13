# ValidationMessage

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3425/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1359`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3425-merge.Sha.8033359577f7e5d5f96c5e20f882e900b0d7a02b/src/Foundation/Validation/ValidationMessage.cs)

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

- [Format(string, ReadOnlySpan<KeyValuePair<string, object?>>)](/LaunchPad/pr-preview/pr-3425/api/rocket.surgery.launchpad.foundation/validationmessage/methods.md#format-string-readonlyspan-keyvaluepair-string-object) : `string` `static` -- Fills in a template.
