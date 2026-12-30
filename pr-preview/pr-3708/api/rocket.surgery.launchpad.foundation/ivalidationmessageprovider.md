# IValidationMessageProvider

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3708/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1586`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3708-merge.Sha.36dddf034920cb443b84d1c6ee411d272e9d36e3/src/Foundation/Validation/IValidationMessageProvider.cs)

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

- [GetTemplate(string, string)](/LaunchPad/pr-preview/pr-3708/api/rocket.surgery.launchpad.foundation/ivalidationmessageprovider/methods.md#gettemplate-string-string) : `string?` `abstract` -- The message template to use for a rule, or `null` to keep the rule's own.
