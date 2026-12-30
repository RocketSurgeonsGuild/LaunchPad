# ValidationErrors

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1784`
- Namespace: `Rocket.Surgery.LaunchPad.Validation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3741-merge.Sha.8c3b9748e0b07dcc6e84121791d58b9e6141b453/foundation/src/Foundation/Validation/ValidationErrors.cs)

The errors of an [Invalid](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/invalid.md) or [UnprocessableEntity](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/unprocessableentity.md) case in the forms gRPC and GraphQL answer them in, which are the same whether the case is a response's or stands for a [ValidationFailedException](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/validationfailedexception.md). HTTP writes the case itself.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Validation;

public static class ValidationErrors
{
    // ...
}
```

## Methods

- [Describe(string?, IReadOnlyDictionary<string, ValidationError[]>)](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/validationerrors/methods.md#describe-string-ireadonlydictionary-string-validationerror) : `string?` `static` -- The detail of a gRPC status, for a person who doesn't read the trailer: the case's own detail, then a line for each error ( `Stages[2].Thrust: Thrust must be greater than 0`), no more than fit in [ValidationLimits.MaxDetailSize](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/validationlimits/properties.md#maxdetailsize). A detail that leaves the errors no room is shortened.
- [ToExtension(IReadOnlyDictionary<string, ValidationError[]>)](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/validationerrors/methods.md#toextension-ireadonlydictionary-string-validationerror) : `IReadOnlyDictionary<string, object?>` `static` -- The `errors` extension of a GraphQL error: the same object as HTTP's `errors`, made of dictionaries, which are what a GraphQL server writes without knowing the type.
- [ToUtf8Json(IReadOnlyDictionary<string, ValidationError[]>)](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/validationerrors/methods.md#toutf8json-ireadonlydictionary-string-validationerror) : `byte[]?` `static` -- The value of gRPC's `validation-failures-bin` trailer: a JSON array with an object for each error, of its `path`, `code`, `message` and `arguments`. There are no more than fit in [ValidationLimits.MaxFailuresSize](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/validationlimits/properties.md#maxfailuressize).
