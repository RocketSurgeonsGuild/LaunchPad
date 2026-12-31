# ProblemDetailsException Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation.md)
- Type: [ProblemDetailsException](/LaunchPad/pr-preview/pr-3611/api/rocket.surgery.launchpad.foundation/problemdetailsexception.md)
- Kind: `Properties`
- Members: `4`

NotFoundException.

<a id="instance"></a>

## Instance

- Name: `Instance`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3611-merge.Sha.805e986a9051b50fd497dce7c4cf899c09035ad4/foundation/src/Foundation/ProblemDetailsException.cs)

The instance for the request

```csharp
public string? Instance { get; init; }
```

<a id="link"></a>

## Link

- Name: `Link`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3611-merge.Sha.805e986a9051b50fd497dce7c4cf899c09035ad4/foundation/src/Foundation/ProblemDetailsException.cs)

Request Type

```csharp
public string? Link { get; init; }
```

<a id="properties"></a>

## Properties

- Name: `Properties`
- Modifiers: `get; init`
- Returns: `IDictionary<string, object?>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3611-merge.Sha.805e986a9051b50fd497dce7c4cf899c09035ad4/foundation/src/Foundation/ProblemDetailsException.cs)

Additional properties

```csharp
public IDictionary<string, object?> Properties { get; init; }
```

<a id="title"></a>

## Title

- Name: `Title`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3611-merge.Sha.805e986a9051b50fd497dce7c4cf899c09035ad4/foundation/src/Foundation/ProblemDetailsException.cs)

Request title

```csharp
public string? Title { get; init; }
```
