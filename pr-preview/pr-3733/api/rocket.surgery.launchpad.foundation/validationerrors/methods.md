# ValidationErrors Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationErrors](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/validationerrors.md)
- Kind: `Methods`
- Members: `3`

The errors of an [Invalid](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/invalid.md) or [UnprocessableEntity](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/unprocessableentity.md) case in the forms gRPC and GraphQL answer them in, which are the same whether the case is a response's or stands for a [ValidationFailedException](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/validationfailedexception.md). HTTP writes the case itself.

<a id="describe"></a>
<a id="describe-string-ireadonlydictionary-string-validationerror"></a>

## Describe(string?, IReadOnlyDictionary<string, ValidationError[]>)

- Name: `Describe(string?, IReadOnlyDictionary<string, ValidationError[]>)`
- Modifiers: `static` `nullable`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3733-merge.Sha.4f0eaa66c62caec7c5274d4e94aa0d04483eabd3/foundation/src/Foundation/Validation/ValidationErrors.cs#L44-L49)

The detail of a gRPC status, for a person who doesn't read the trailer: the case's own detail, then a line for each error ( `Stages[2].Thrust: Thrust must be greater than 0`), no more than fit in [ValidationLimits.MaxDetailSize](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/validationlimits/properties.md#maxdetailsize). A detail that leaves the errors no room is shortened.

```csharp
public static class ValidationErrors
{
    public static string? Describe(
        string? detail,
        IReadOnlyDictionary<string, ValidationError[]>? errors)
    {
        // ...
    }
}
```

## Parameters

- `detail` (`string?`)
  The detail of the case.
- `errors` (`IReadOnlyDictionary<string, ValidationError[]>`)
  The errors of the case, by path.

## Returns

`string?` -- The text, or `null` where the case has neither.

<a id="toextension"></a>
<a id="toextension-ireadonlydictionary-string-validationerror"></a>

## ToExtension(IReadOnlyDictionary<string, ValidationError[]>)

- Name: `ToExtension(IReadOnlyDictionary<string, ValidationError[]>)`
- Modifiers: `static`
- Returns: `IReadOnlyDictionary<string, object?>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3733-merge.Sha.4f0eaa66c62caec7c5274d4e94aa0d04483eabd3/foundation/src/Foundation/Validation/ValidationErrors.cs#L60-L73)

The `errors` extension of a GraphQL error: the same object as HTTP's `errors`, made of dictionaries, which are what a GraphQL server writes without knowing the type.

```csharp
public static class ValidationErrors
{
    public static IReadOnlyDictionary<string, object?> ToExtension(
        IReadOnlyDictionary<string, ValidationError[]> errors)
    {
        // ...
    }
}
```

## Parameters

- `errors` (`IReadOnlyDictionary<string, ValidationError[]>`)
  The errors of the case, by path.

## Returns

`IReadOnlyDictionary<string, object?>` -- A list of objects for each path.

<a id="toutf8json"></a>
<a id="toutf8json-ireadonlydictionary-string-validationerror"></a>

## ToUtf8Json(IReadOnlyDictionary<string, ValidationError[]>)

- Name: `ToUtf8Json(IReadOnlyDictionary<string, ValidationError[]>)`
- Modifiers: `static` `nullable`
- Returns: `byte[]?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3733-merge.Sha.4f0eaa66c62caec7c5274d4e94aa0d04483eabd3/foundation/src/Foundation/Validation/ValidationErrors.cs#L24-L31)

The value of gRPC's `validation-failures-bin` trailer: a JSON array with an object for each error, of its `path`, `code`, `message` and `arguments`. There are no more than fit in [ValidationLimits.MaxFailuresSize](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/validationlimits/properties.md#maxfailuressize).

```csharp
public static class ValidationErrors
{
    public static byte[]? ToUtf8Json(
        IReadOnlyDictionary<string, ValidationError[]>? errors)
    {
        // ...
    }
}
```

## Parameters

- `errors` (`IReadOnlyDictionary<string, ValidationError[]>`)
  The errors of the case, by path.

## Returns

`byte[]?` -- The UTF-8 bytes, or `null` where the case has no errors and needs no trailer.
