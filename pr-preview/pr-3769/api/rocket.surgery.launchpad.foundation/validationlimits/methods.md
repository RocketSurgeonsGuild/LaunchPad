# ValidationLimits Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3769/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationLimits](/LaunchPad/pr-preview/pr-3769/api/rocket.surgery.launchpad.foundation/validationlimits.md)
- Kind: `Methods`
- Members: `2`

How much validating one request may cost, and how much an answer says of what is wrong with it. Change them with `services.Configure<ValidationLimits>(limits => limits.MaxFailures = 20)`; a value that makes no sense stops the application when it starts.

<a id="begin"></a>

## Begin

- Name: `Begin`
- Returns: [ValidationLimitsScope](/LaunchPad/pr-preview/pr-3769/api/rocket.surgery.launchpad.foundation/validationlimitsscope.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3769-merge.Sha.e445a023880981bae25a43cb93e02a874eafa533/foundation/src/Foundation/Validation/ValidationLimits.cs#L80-L83)

Applies the limits to everything that is validated until the result is disposed, together: the patterns share one [ValidationLimits.MaxPatternTime](/LaunchPad/pr-preview/pr-3769/api/rocket.surgery.launchpad.foundation/validationlimits/properties.md#maxpatterntime). LaunchPad's mediator behaviors, transports and form component do this; an application that calls an `Validation.IValidator`1` itself can use [ValidationLimits.ValidateAsync(IValidator<T>, T, CancellationToken)](/LaunchPad/pr-preview/pr-3769/api/rocket.surgery.launchpad.foundation/validationlimits/methods.md#validateasync-ivalidator-t-t-cancellationtoken), and has no limit for all patterns together otherwise. Where limits already apply this does nothing: the outer ones count for the whole request.

```csharp
public sealed class ValidationLimits
{
    public ValidationLimitsScope Begin()
    {
        // ...
    }
}
```

## Returns

[ValidationLimitsScope](/LaunchPad/pr-preview/pr-3769/api/rocket.surgery.launchpad.foundation/validationlimitsscope.md) -- What ends the limits.

<a id="validateasync"></a>
<a id="validateasync-ivalidator-t-t-cancellationtoken"></a>

## ValidateAsync(IValidator<T>, T, CancellationToken)

- Name: `ValidateAsync(IValidator<T>, T, CancellationToken)`
- Returns: `ValueTask<ValidationResult>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3769-merge.Sha.e445a023880981bae25a43cb93e02a874eafa533/foundation/src/Foundation/Validation/ValidationLimits.cs#L96-L97)

Validates a value within the limits.

```csharp
public sealed class ValidationLimits
{
    public ValueTask<ValidationResult> ValidateAsync<T>(
        IValidator<T> validator,
        T value,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        // ...
    }
}
```

## Parameters

- `validator` ([IValidator<T>](/LaunchPad/pr-preview/pr-3769/api/rocket.surgery.launchpad.foundation/ivalidator-1.md))
  The validator.
- `value` (`T`)
  The value.
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`ValueTask<ValidationResult>` -- The rules the value did not meet.
