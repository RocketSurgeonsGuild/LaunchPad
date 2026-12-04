# ValidationFailure Properties

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation.md)
- Type: [ValidationFailure](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/validationfailure.md)
- Kind: `Properties`
- Members: `5`

One rule a value did not meet.

<a id="arguments"></a>

## Arguments

- Name: `Arguments`
- Modifiers: `get; init`
- Returns: `ImmutableArray<KeyValuePair<string, object?>>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3392-merge.Sha.fee559d2723d71eeb8b735b27ac2e23e247ceb56/src/Validation/ValidationFailure.cs)

The values of the message's placeholders, by name, for a caller that writes the message itself.

```csharp
public ImmutableArray<KeyValuePair<string, object?>> Arguments { get; init; }
```

<a id="code"></a>

## Code

- Name: `Code`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3392-merge.Sha.fee559d2723d71eeb8b735b27ac2e23e247ceb56/src/Validation/ValidationFailure.cs)

The rule's code, which stays the same whatever the message says: `MaxLength`.

```csharp
public string Code { get; init; }
```

<a id="message"></a>

## Message

- Name: `Message`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3392-merge.Sha.fee559d2723d71eeb8b735b27ac2e23e247ceb56/src/Validation/ValidationFailure.cs)

The message, with its placeholders filled in.

```csharp
public string Message { get; init; }
```

<a id="path"></a>

## Path

- Name: `Path`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3392-merge.Sha.fee559d2723d71eeb8b735b27ac2e23e247ceb56/src/Validation/ValidationFailure.cs)

The member the rule is about, from the validated value: `Stages[2].Thrust`. Empty for a rule about the whole value.

```csharp
public string Path { get; init; }
```

<a id="severity"></a>

## Severity

- Name: `Severity`
- Modifiers: `get; init`
- Returns: [ValidationSeverity](/LaunchPad/pr-preview/pr-3392/api/rocket.surgery.launchpad.validation/validationseverity.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3392-merge.Sha.fee559d2723d71eeb8b735b27ac2e23e247ceb56/src/Validation/ValidationFailure.cs)

How serious the failure is.

```csharp
public ValidationSeverity Severity { get; init; }
```
