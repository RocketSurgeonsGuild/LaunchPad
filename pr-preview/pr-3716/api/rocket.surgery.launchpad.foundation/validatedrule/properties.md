# ValidatedRule Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidatedRule](/LaunchPad/pr-preview/pr-3716/api/rocket.surgery.launchpad.foundation/validatedrule.md)
- Kind: `Properties`
- Members: `4`

One rule of a member.

<a id="arguments"></a>

## Arguments

- Name: `Arguments`
- Modifiers: `get; init`
- Returns: `IReadOnlyList<string>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3716-merge.Sha.1769be581a9197334a97a9d40c82fcf145d5b179/foundation/src/Foundation/Validation/ValidationManifest.cs)

Its arguments as they were written: a number, a string in quotes, or an expression.

```csharp
public IReadOnlyList<string> Arguments { get; init; }
```

<a id="foreachitem"></a>

## ForEachItem

- Name: `ForEachItem`
- Modifiers: `get; init`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3716-merge.Sha.1769be581a9197334a97a9d40c82fcf145d5b179/foundation/src/Foundation/Validation/ValidationManifest.cs)

Whether the rule is about each item of the member, a collection.

```csharp
public bool ForEachItem { get; init; }
```

<a id="isconditional"></a>

## IsConditional

- Name: `IsConditional`
- Modifiers: `get; init`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3716-merge.Sha.1769be581a9197334a97a9d40c82fcf145d5b179/foundation/src/Foundation/Validation/ValidationManifest.cs)

Whether a value that does not meet the rule may still be accepted: the rule has a condition, or is not an error.

```csharp
public bool IsConditional { get; init; }
```

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3716-merge.Sha.1769be581a9197334a97a9d40c82fcf145d5b179/foundation/src/Foundation/Validation/ValidationManifest.cs)

The rule: `MaxLength`.

```csharp
public string Name { get; init; }
```
