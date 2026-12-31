# ValidationError Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3800/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationError](/LaunchPad/pr-preview/pr-3800/api/rocket.surgery.launchpad.foundation/validationerror.md)
- Kind: `Properties`
- Members: `3`

One reason a request is not valid, as every transport tells its client: in the `Errors` of [Invalid](/LaunchPad/pr-preview/pr-3800/api/rocket.surgery.launchpad.foundation/invalid.md) and [UnprocessableEntity](/LaunchPad/pr-preview/pr-3800/api/rocket.surgery.launchpad.foundation/unprocessableentity.md), by the path of the member it is about.

<a id="arguments"></a>

## Arguments

- Name: `Arguments`
- Modifiers: `get; init`
- Returns: `IReadOnlyDictionary<string, string>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3800-merge.Sha.79069aa145b9dfd492e76a9009400011f17b10a1/foundation/src/Foundation/Problems.cs)

The values of the message's placeholders as text, by name, for a client that writes the message itself. The value the client sent is not among them, and one that is null is left out.

```csharp
public IReadOnlyDictionary<string, string> Arguments { get; init; }
```

<a id="code"></a>

## Code

- Name: `Code`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3800-merge.Sha.79069aa145b9dfd492e76a9009400011f17b10a1/foundation/src/Foundation/Problems.cs)

What is wrong, for a program: it stays the same whatever the message says. For a rule of a validator, the rule's code ( `MaxLength`).

```csharp
public string Code { get; init; }
```

<a id="message"></a>

## Message

- Name: `Message`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3800-merge.Sha.79069aa145b9dfd492e76a9009400011f17b10a1/foundation/src/Foundation/Problems.cs)

What is wrong, for a person.

```csharp
public string Message { get; init; }
```
