# ValidationFailedException Constructors

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation.md)
- Type: [ValidationFailedException](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/validationfailedexception.md)
- Kind: `Constructors`
- Members: `4`

A value did not meet its rules. It carries the result, which each transport answers in its own error shape: a 422 with problem details over HTTP, `InvalidArgument` over gRPC, one error for each failure in GraphQL.

<a id="constructor"></a>

## ValidationFailedException

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3385-merge.Sha.fae2f2f497d93e937e15b4902a71af2da42f73d0/src/Validation/ValidationFailedException.cs#L13)

Creates the exception with no result.

```csharp
public sealed class ValidationFailedException
{
    public ValidationFailedException()
    {
        // ...
    }
}
```

<a id="constructor-string"></a>

## ValidationFailedException(string)

- Name: `Constructor(string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3385-merge.Sha.fae2f2f497d93e937e15b4902a71af2da42f73d0/src/Validation/ValidationFailedException.cs#L19)

Creates the exception with a message and no result.

```csharp
public sealed class ValidationFailedException
{
    public ValidationFailedException(
        string message)
    {
        // ...
    }
}
```

## Parameters

- `message` (`string`)
  The message.

<a id="constructor-string-exception"></a>

## ValidationFailedException(string, Exception)

- Name: `Constructor(string, Exception)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3385-merge.Sha.fae2f2f497d93e937e15b4902a71af2da42f73d0/src/Validation/ValidationFailedException.cs#L26)

Creates the exception with a message and no result.

```csharp
public sealed class ValidationFailedException
{
    public ValidationFailedException(
        string message,
        Exception innerException)
    {
        // ...
    }
}
```

## Parameters

- `message` (`string`)
  The message.
- `innerException` (`Exception`)
  What caused it.

<a id="constructor-validationresult"></a>

## ValidationFailedException(ValidationResult)

- Name: `Constructor(ValidationResult)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3385-merge.Sha.fae2f2f497d93e937e15b4902a71af2da42f73d0/src/Validation/ValidationFailedException.cs#L32)

Creates the exception for a result that has errors.

```csharp
public sealed class ValidationFailedException
{
    public ValidationFailedException(
        ValidationResult result)
    {
        // ...
    }
}
```

## Parameters

- `result` ([ValidationResult](/LaunchPad/pr-preview/pr-3385/api/rocket.surgery.launchpad.validation/validationresult.md))
  The result of the validation.
