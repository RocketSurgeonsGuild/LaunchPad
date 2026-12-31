# ValidationFailedException Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationFailedException](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.foundation/validationfailedexception.md)
- Kind: `Constructors`
- Members: `4`

A value did not meet its rules. It carries the result, which each transport answers in its own error shape: a 422 with problem details over HTTP, `InvalidArgument` over gRPC, one error for each failure in GraphQL.

<a id="constructor"></a>

## ValidationFailedException

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3771-merge.Sha.3049fb5fcfb63a5da48c818479d0127537a014ee/foundation/src/Foundation/Validation/ValidationFailedException.cs#L13)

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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3771-merge.Sha.3049fb5fcfb63a5da48c818479d0127537a014ee/foundation/src/Foundation/Validation/ValidationFailedException.cs#L19)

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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3771-merge.Sha.3049fb5fcfb63a5da48c818479d0127537a014ee/foundation/src/Foundation/Validation/ValidationFailedException.cs#L26)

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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3771-merge.Sha.3049fb5fcfb63a5da48c818479d0127537a014ee/foundation/src/Foundation/Validation/ValidationFailedException.cs#L32)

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

- `result` ([ValidationResult](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.foundation/validationresult.md))
  The result of the validation.
