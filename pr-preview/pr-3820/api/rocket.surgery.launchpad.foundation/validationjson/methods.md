# ValidationJson Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationJson](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationjson.md)
- Kind: `Methods`
- Members: `4`

Failures as JSON, written without a serializer: what a transport sends where it has no shape of its own for them (an HTTP header, a gRPC trailer). Each failure is an object of its `path`, `code`, `message`, `severity` and `arguments`, the values of the message's placeholders as text, without the value the client sent.

<a id="format"></a>
<a id="format-object"></a>

## Format(object?)

- Name: `Format(object?)`
- Modifiers: `static` `nullable`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3820-merge.Sha.311dd8b3f75ab962a9516293f40e38d9bbc4b74d/foundation/src/Foundation/Validation/ValidationJson.cs#L20-L28)

The value of a message's placeholder as text a client can read back: a number or a date in its invariant form.

```csharp
public static class ValidationJson
{
    public static string? Format(
        object? value)
    {
        // ...
    }
}
```

## Parameters

- `value` (`object?`)
  The value.

## Returns

`string?` -- The text, or `null` for no value.

<a id="totext"></a>
<a id="totext-ienumerable-validationfailure-validationlimits"></a>

## ToText(IEnumerable<ValidationFailure>, ValidationLimits?)

- Name: `ToText(IEnumerable<ValidationFailure>, ValidationLimits?)`
- Modifiers: `static`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3820-merge.Sha.311dd8b3f75ab962a9516293f40e38d9bbc4b74d/foundation/src/Foundation/Validation/ValidationJson.cs#L66)

Failures as a JSON array in ASCII, for the `Validation-Notices` header: every other character is escaped.

```csharp
public static class ValidationJson
{
    public static string ToText(
        IEnumerable<ValidationFailure> failures,
        ValidationLimits? limits = null)
    {
        // ...
    }
}
```

## Parameters

- `failures` ([IEnumerable<ValidationFailure>](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationfailure.md))
  The failures.
- `limits` ([ValidationLimits?](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationlimits.md)) `optional`
  With them, there are no more than fit in [ValidationLimits.MaxNoticesSize](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationlimits/properties.md#maxnoticessize).

## Returns

`string` -- The text.

<a id="toutf8bytes"></a>
<a id="toutf8bytes-ienumerable-validationfailure-validationlimits"></a>

## ToUtf8Bytes(IEnumerable<ValidationFailure>, ValidationLimits?)

- Name: `ToUtf8Bytes(IEnumerable<ValidationFailure>, ValidationLimits?)`
- Modifiers: `static`
- Returns: `byte[]`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3820-merge.Sha.311dd8b3f75ab962a9516293f40e38d9bbc4b74d/foundation/src/Foundation/Validation/ValidationJson.cs#L57)

Failures as the UTF-8 bytes of a JSON array, for gRPC's `validation-notices-bin` trailer.

```csharp
public static class ValidationJson
{
    public static byte[] ToUtf8Bytes(
        IEnumerable<ValidationFailure> failures,
        ValidationLimits? limits = null)
    {
        // ...
    }
}
```

## Parameters

- `failures` ([IEnumerable<ValidationFailure>](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationfailure.md))
  The failures.
- `limits` ([ValidationLimits?](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationlimits.md)) `optional`
  With them, there are no more than fit in [ValidationLimits.MaxNoticesSize](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationlimits/properties.md#maxnoticessize) once gRPC has written the bytes in base 64.

## Returns

`byte[]` -- The bytes.

<a id="write"></a>
<a id="write-utf8jsonwriter-ienumerable-validationfailure"></a>

## Write(Utf8JsonWriter, IEnumerable<ValidationFailure>)

- Name: `Write(Utf8JsonWriter, IEnumerable<ValidationFailure>)`
- Modifiers: `static`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3820-merge.Sha.311dd8b3f75ab962a9516293f40e38d9bbc4b74d/foundation/src/Foundation/Validation/ValidationJson.cs#L37-L46)

Writes failures as a JSON array.

```csharp
public static class ValidationJson
{
    public static void Write(
        Utf8JsonWriter writer,
        IEnumerable<ValidationFailure> failures)
    {
        // ...
    }
}
```

## Parameters

- `writer` (`Utf8JsonWriter`)
  The writer.
- `failures` ([IEnumerable<ValidationFailure>](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationfailure.md))
  The failures.
