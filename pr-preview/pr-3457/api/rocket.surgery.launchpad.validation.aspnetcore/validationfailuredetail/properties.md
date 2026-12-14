# ValidationFailureDetail Properties

- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/pr-preview/pr-3457/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Type: [ValidationFailureDetail](/LaunchPad/pr-preview/pr-3457/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail.md)
- Kind: `Properties`
- Members: `5`

One rule a request did not meet.

<a id="arguments"></a>

## Arguments

- Name: `Arguments`
- Modifiers: `get; init`
- Returns: `IDictionary<string, string?>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3457-merge.Sha.b0ae2896e5a857fde7e3e4482e090a32f0e40e3a/src/Validation.AspNetCore/Validation/ValidationFailedProblemDetails.cs)

The values of the message's placeholders, as text, for a client that writes the message itself.

```csharp
public IDictionary<string, string?> Arguments { get; init; }
```

<a id="code"></a>

## Code

- Name: `Code`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3457-merge.Sha.b0ae2896e5a857fde7e3e4482e090a32f0e40e3a/src/Validation.AspNetCore/Validation/ValidationFailedProblemDetails.cs)

The rule's code, which stays the same whatever the message says.

```csharp
public string Code { get; init; }
```

<a id="message"></a>

## Message

- Name: `Message`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3457-merge.Sha.b0ae2896e5a857fde7e3e4482e090a32f0e40e3a/src/Validation.AspNetCore/Validation/ValidationFailedProblemDetails.cs)

The message.

```csharp
public string Message { get; init; }
```

<a id="path"></a>

## Path

- Name: `Path`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3457-merge.Sha.b0ae2896e5a857fde7e3e4482e090a32f0e40e3a/src/Validation.AspNetCore/Validation/ValidationFailedProblemDetails.cs)

The member the rule is about, from the request: `Stages[2].Thrust`.

```csharp
public string Path { get; init; }
```

<a id="severity"></a>

## Severity

- Name: `Severity`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3457-merge.Sha.b0ae2896e5a857fde7e3e4482e090a32f0e40e3a/src/Validation.AspNetCore/Validation/ValidationFailedProblemDetails.cs)

How serious it is: `Error`, `Warning` or `Info`.

```csharp
public string Severity { get; init; }
```
