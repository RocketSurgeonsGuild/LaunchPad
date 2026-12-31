# ValidationMessage Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationMessage](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/validationmessage.md)
- Kind: `Methods`
- Members: `1`

Fills in the placeholders of a message template: `{Name}`, `{Value}` and a rule's own, each with an optional format ( `{Value:C}`). `{{` and `}}` are literal braces, and a placeholder with no value is left as it is written.

<a id="format"></a>
<a id="format-string-readonlyspan-keyvaluepair-string-object"></a>

## Format(string, ReadOnlySpan<KeyValuePair<string, object?>>)

- Name: `Format(string, ReadOnlySpan<KeyValuePair<string, object?>>)`
- Modifiers: `static`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.fb12844258501ed33f2dec61d2ff36161b3292ee/foundation/src/Foundation/Validation/ValidationMessage.cs#L21-L60)

Fills in a template.

```csharp
public static class ValidationMessage
{
    public static string Format(
        string template,
        ReadOnlySpan<KeyValuePair<string, object?>> arguments)
    {
        // ...
    }
}
```

## Parameters

- `template` (`string`)
  The template.
- `arguments` (`ReadOnlySpan<KeyValuePair<string, object?>>`)
  The values of the placeholders, by name.

## Returns

`string` -- The message.
