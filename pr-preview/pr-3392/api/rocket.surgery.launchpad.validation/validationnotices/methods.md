# ValidationNotices Methods

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation.md)
- Type: [ValidationNotices](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/validationnotices.md)
- Kind: `Methods`
- Members: `3`

What the validations of one request had to say that did not reject it: the warnings and the information. Whatever validates a request adds them here, and the transport sends them with the response: a header over HTTP, a trailer over gRPC, an extension of a GraphQL result.

<a id="add"></a>
<a id="add-validationresult"></a>

## Add(ValidationResult)

- Name: `Add(ValidationResult)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3392-merge.Sha.fee559d2723d71eeb8b735b27ac2e23e247ceb56/src/Validation/ValidationNotices.cs#L67-L74)

Adds what a result holds that is not an error.

```csharp
public sealed class ValidationNotices
{
    public void Add(
        ValidationResult result)
    {
        // ...
    }
}
```

## Parameters

- `result` ([ValidationResult](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/validationresult.md))
  The result of a validation.

<a id="begin"></a>

## Begin

- Name: `Begin`
- Modifiers: `static`
- Returns: [ValidationNotices](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/validationnotices.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3392-merge.Sha.fee559d2723d71eeb8b735b27ac2e23e247ceb56/src/Validation/ValidationNotices.cs#L30-L32)

Begins the notices of a request: they are [ValidationNotices.Current](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/validationnotices/properties.md#current) for everything the caller awaits from here on.

```csharp
public sealed class ValidationNotices
{
    public static ValidationNotices Begin()
    {
        // ...
    }
}
```

## Returns

[ValidationNotices](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/validationnotices.md) -- The notices, which the caller sends with the response.

<a id="tolist"></a>

## ToList

- Name: `ToList`
- Returns: [IReadOnlyList<ValidationFailure>](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/validationfailure.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3392-merge.Sha.fee559d2723d71eeb8b735b27ac2e23e247ceb56/src/Validation/ValidationNotices.cs#L55-L59)

The warnings and information so far.

```csharp
public sealed class ValidationNotices
{
    public IReadOnlyList<ValidationFailure> ToList()
    {
        // ...
    }
}
```

## Returns

[IReadOnlyList<ValidationFailure>](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/validationfailure.md) -- A copy: more may be added while the request runs.
