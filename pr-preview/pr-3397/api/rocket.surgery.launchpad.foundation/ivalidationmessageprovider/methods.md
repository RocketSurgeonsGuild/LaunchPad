# IValidationMessageProvider Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3397/api/rocket.surgery.launchpad.foundation.md)
- Type: [IValidationMessageProvider](/LaunchPad/pr-preview/pr-3397/api/rocket.surgery.launchpad.foundation/ivalidationmessageprovider.md)
- Kind: `Methods`
- Members: `1`

Replaces the messages of rules, by code: an application registers one to reword or translate them without changing a rule.

<a id="gettemplate"></a>
<a id="gettemplate-string-string"></a>

## GetTemplate(string, string)

- Name: `GetTemplate(string, string)`
- Modifiers: `abstract` `nullable`
- Returns: `string?`

The message template to use for a rule, or `null` to keep the rule's own.

```csharp
public interface IValidationMessageProvider
{
    public abstract string? GetTemplate(
        string code,
        string defaultTemplate)
    {
        // ...
    }
}
```

## Parameters

- `code` (`string`)
  The rule's code.
- `defaultTemplate` (`string`)
  The rule's own template, with its placeholders ( `{Name}`, `{Value}`, `{Max}`, ...).

## Returns

`string?` -- A template with the same placeholders, or `null`.
