# ValidationNotices Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationNotices](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationnotices.md)
- Kind: `Methods`
- Members: `4`

What the validations of one request had to say that did not reject it: the warnings and the information. Whatever validates a request adds them here, and the transport sends them with the response: a header over HTTP, a trailer over gRPC, an extension of a GraphQL result.

<a id="add"></a>
<a id="add-validationresult"></a>

## Add(ValidationResult)

- Name: `Add(ValidationResult)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3820-merge.Sha.311dd8b3f75ab962a9516293f40e38d9bbc4b74d/foundation/src/Foundation/Validation/ValidationNotices.cs#L92-L118)

Adds what a result holds that is not an error, unless the notices are complete.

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

- `result` ([ValidationResult](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationresult.md))
  The result of a validation.

<a id="begin"></a>
<a id="begin-validationlimits"></a>

## Begin(ValidationLimits?)

- Name: `Begin(ValidationLimits?)`
- Modifiers: `static`
- Returns: [ValidationNotices](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationnotices.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3820-merge.Sha.311dd8b3f75ab962a9516293f40e38d9bbc4b74d/foundation/src/Foundation/Validation/ValidationNotices.cs#L38-L40)

Begins the notices of a request: they are [ValidationNotices.Current](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationnotices/properties.md#current) for everything the caller awaits from here on.

```csharp
public sealed class ValidationNotices
{
    public static ValidationNotices Begin(
        ValidationLimits? limits = null)
    {
        // ...
    }
}
```

## Parameters

- `limits` ([ValidationLimits?](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationlimits.md)) `optional`
  The application's limits: the defaults when null.

## Returns

[ValidationNotices](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationnotices.md) -- The notices, which the caller sends with the response.

<a id="complete"></a>

## Complete

- Name: `Complete`
- Returns: [IReadOnlyList<ValidationFailure>](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationfailure.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3820-merge.Sha.311dd8b3f75ab962a9516293f40e38d9bbc4b74d/foundation/src/Foundation/Validation/ValidationNotices.cs#L79-L84)

Ends the notices: what is added from here on is dropped, as the response is on its way. A connection that stays open after its response has begun, as a WebSocket does, would otherwise gather what nobody will read.

```csharp
public sealed class ValidationNotices
{
    public IReadOnlyList<ValidationFailure> Complete()
    {
        // ...
    }
}
```

## Returns

[IReadOnlyList<ValidationFailure>](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationfailure.md) -- The warnings and information, for the response.

<a id="tolist"></a>

## ToList

- Name: `ToList`
- Returns: [IReadOnlyList<ValidationFailure>](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationfailure.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3820-merge.Sha.311dd8b3f75ab962a9516293f40e38d9bbc4b74d/foundation/src/Foundation/Validation/ValidationNotices.cs#L66-L70)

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

[IReadOnlyList<ValidationFailure>](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationfailure.md) -- A copy: more may be added while the request runs. Where there are more than [ValidationLimits.MaxFailures](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationlimits/properties.md#maxfailures) it ends with an entry that says so ( [ValidationLimits.MoreFailures](/LaunchPad/pr-preview/pr-3820/api/rocket.surgery.launchpad.foundation/validationlimits/fields.md#morefailures)).
