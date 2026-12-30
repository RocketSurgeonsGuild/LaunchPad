# ValidationResult Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationResult](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.foundation/validationresult.md)
- Kind: `Properties`
- Members: `5`

What validating a value found: every rule it did not meet. A result with no [ValidationSeverity.Error](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.foundation/validationseverity/fields.md) is valid, whatever warnings and information it carries.

<a id="errors"></a>

## Errors

- Name: `Errors`
- Modifiers: `get`
- Returns: [IEnumerable<ValidationFailure>](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.foundation/validationfailure.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3719-merge.Sha.d3fea9372b964d45066415e88b2e4ad8ddd801dc/foundation/src/Foundation/Validation/ValidationResult.cs#L66)

The failures that are errors.

```csharp
public IEnumerable<ValidationFailure> Errors { get; }
```

<a id="failures"></a>

## Failures

- Name: `Failures`
- Modifiers: `get`
- Returns: `ImmutableArray<ValidationFailure>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3719-merge.Sha.d3fea9372b964d45066415e88b2e4ad8ddd801dc/foundation/src/Foundation/Validation/ValidationResult.cs#L44)

Every failure, of any severity, in the order the rules ran.

```csharp
public ImmutableArray<ValidationFailure> Failures { get; }
```

<a id="isinvalid"></a>

## IsInvalid

- Name: `IsInvalid`
- Modifiers: `get`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3719-merge.Sha.d3fea9372b964d45066415e88b2e4ad8ddd801dc/foundation/src/Foundation/Validation/ValidationResult.cs#L54)

Whether any failure is an [ValidationSeverity.Error](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.foundation/validationseverity/fields.md).

```csharp
public bool IsInvalid { get; }
```

<a id="isvalid"></a>

## IsValid

- Name: `IsValid`
- Modifiers: `get`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3719-merge.Sha.d3fea9372b964d45066415e88b2e4ad8ddd801dc/foundation/src/Foundation/Validation/ValidationResult.cs#L49)

Whether no failure is an [ValidationSeverity.Error](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.foundation/validationseverity/fields.md).

```csharp
public bool IsValid { get; }
```

<a id="valid"></a>

## Valid

- Name: `Valid`
- Modifiers: `static` `get`
- Returns: [ValidationResult](/LaunchPad/pr-preview/pr-3719/api/rocket.surgery.launchpad.foundation/validationresult.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3719-merge.Sha.d3fea9372b964d45066415e88b2e4ad8ddd801dc/foundation/src/Foundation/Validation/ValidationResult.cs#L39)

A result with no failures.

```csharp
public static ValidationResult Valid { get; }
```
