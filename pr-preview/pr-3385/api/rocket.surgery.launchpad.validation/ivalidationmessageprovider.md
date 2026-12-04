# IValidationMessageProvider

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation.md)
- Version: `2.0.1-pr.1344`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3385-merge.Sha.d668e240929bc38690e431770419efe5ca5c2286/src/Validation/IValidationMessageProvider.cs)

Replaces the messages of rules, by code: an application registers one to reword or translate them without changing a rule.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public interface IValidationMessageProvider
{
    // ...
}
```

## Methods

- [GetTemplate(string, string)](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/ivalidationmessageprovider/methods.md#gettemplate-string-string) : `string?` `abstract` -- The message template to use for a rule, or `null` to keep the rule's own.
