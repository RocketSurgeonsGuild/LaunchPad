# ValidationJson

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1585`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.f310ffcdba6310a330cd32ab064d8e711b2ecdd5/foundation/src/Foundation/Validation/ValidationJson.cs)

Failures as JSON, written without a serializer: what a transport sends where it has no shape of its own for them (an HTTP header, a gRPC trailer). Each failure is an object of its `path`, `code`, `message`, `severity` and `arguments`, the values of the message's placeholders as text, without the value the client sent.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public static class ValidationJson
{
    // ...
}
```

## Methods

- [Format(object?)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/validationjson/methods.md#format-object) : `string?` `static` -- The value of a message's placeholder as text a client can read back: a number or a date in its invariant form.
- [ToText(IEnumerable<ValidationFailure>, ValidationLimits?)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/validationjson/methods.md#totext-ienumerable-validationfailure-validationlimits) : `string` `static` -- Failures as a JSON array in ASCII, for the `Validation-Notices` header: every other character is escaped.
- [ToUtf8Bytes(IEnumerable<ValidationFailure>, ValidationLimits?)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/validationjson/methods.md#toutf8bytes-ienumerable-validationfailure-validationlimits) : `byte[]` `static` -- Failures as the UTF-8 bytes of a JSON array, for gRPC's `validation-notices-bin` trailer.
- [Write(Utf8JsonWriter, IEnumerable<ValidationFailure>)](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/validationjson/methods.md#write-utf8jsonwriter-ienumerable-validationfailure) `static` -- Writes failures as a JSON array.
