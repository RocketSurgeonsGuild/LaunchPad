# ValidationMessage

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1338`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3384-merge.Sha.0c34481475d5bb3056bf5de5af07bbb2b9aba4cd/src/Validation/ValidationMessage.cs)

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

- [Format(string, ReadOnlySpan<KeyValuePair<string, object?>>)](/LaunchPad/pr-preview/pr-3384/api/rocket.surgery.launchpad.validation/validationmessage/methods.md#format-string-readonlyspan-keyvaluepair-string-object) : `string` `static` -- Fills in a template.
