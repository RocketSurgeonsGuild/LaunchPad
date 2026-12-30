# ValidationJson

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1519`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3764-merge.Sha.a89de20903265a682d81685e495d8e0938230196/foundation/src/Foundation/Validation/ValidationJson.cs)

Failures as JSON, written without a serializer: what a transport sends where it has no shape of its own for them (an HTTP header, a gRPC trailer). Each failure is an object of its `path`, `code`, `message`, `severity` and `arguments`, the values of the message's placeholders as text.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public static class ValidationJson
{
    // ...
}
```

## Methods

- [Format(object?)](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation/validationjson/methods.md#format-object) : `string?` `static` -- The value of a message's placeholder as text a client can read back: a number or a date in its invariant form.
- [ToText(IEnumerable<ValidationFailure>)](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation/validationjson/methods.md#totext-ienumerable-validationfailure) : `string` `static` -- Failures as a JSON array in ASCII: every other character is escaped, so the text can be an HTTP header.
- [ToUtf8Bytes(IEnumerable<ValidationFailure>)](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation/validationjson/methods.md#toutf8bytes-ienumerable-validationfailure) : `byte[]` `static` -- Failures as the UTF-8 bytes of a JSON array.
- [Write(Utf8JsonWriter, IEnumerable<ValidationFailure>)](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation/validationjson/methods.md#write-utf8jsonwriter-ienumerable-validationfailure) `static` -- Writes failures as a JSON array.
