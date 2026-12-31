# IdempotencyCaller Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3841/api/rocket.surgery.launchpad.foundation.md)
- Type: [IdempotencyCaller](/LaunchPad/pr-preview/pr-3841/api/rocket.surgery.launchpad.foundation/idempotencycaller.md)
- Kind: `Properties`
- Members: `4`

Whose idempotency key it is, as an [IIdempotencyScope](/LaunchPad/pr-preview/pr-3841/api/rocket.surgery.launchpad.foundation/iidempotencyscope.md) answers it: a caller with a name of its own, nobody ( [IdempotencyCaller.Anonymous](/LaunchPad/pr-preview/pr-3841/api/rocket.surgery.launchpad.foundation/idempotencycaller/properties.md#anonymous)), or a caller that can't be told from another ( [IdempotencyCaller.Unknown](/LaunchPad/pr-preview/pr-3841/api/rocket.surgery.launchpad.foundation/idempotencycaller/properties.md#unknown)), whose request fails.

<a id="anonymous"></a>

## Anonymous

- Name: `Anonymous`
- Modifiers: `static` `get`
- Returns: [IdempotencyCaller](/LaunchPad/pr-preview/pr-3841/api/rocket.surgery.launchpad.foundation/idempotencycaller.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3841-merge.Sha.fca232a23d47ae6507d6b9aaa19b5b2d6585ec13/foundation/src/Foundation/Idempotency/IdempotencyCaller.cs#L21)

There is no caller, such as in a request nobody signed in for: the key belongs to the operation, and everyone without a name shares it.

```csharp
public static IdempotencyCaller Anonymous { get; }
```

<a id="isunknown"></a>

## IsUnknown

- Name: `IsUnknown`
- Modifiers: `get`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3841-merge.Sha.fca232a23d47ae6507d6b9aaa19b5b2d6585ec13/foundation/src/Foundation/Idempotency/IdempotencyCaller.cs#L27)

Whether there is a caller that can't be told from others.

```csharp
public bool IsUnknown { get; }
```

<a id="name"></a>

## Name

- Name: `Name`
- Modifiers: `nullable` `get`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3841-merge.Sha.fca232a23d47ae6507d6b9aaa19b5b2d6585ec13/foundation/src/Foundation/Idempotency/IdempotencyCaller.cs#L24)

What tells the caller from every other one, or null when nothing does or there is none.

```csharp
public string? Name { get; }
```

<a id="unknown"></a>

## Unknown

- Name: `Unknown`
- Modifiers: `static` `get`
- Returns: [IdempotencyCaller](/LaunchPad/pr-preview/pr-3841/api/rocket.surgery.launchpad.foundation/idempotencycaller.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3841-merge.Sha.fca232a23d47ae6507d6b9aaa19b5b2d6585ec13/foundation/src/Foundation/Idempotency/IdempotencyCaller.cs#L18)

There is a caller, and nothing tells it from others, so that it could get the response stored for one of them: a request with a key fails.

```csharp
public static IdempotencyCaller Unknown { get; }
```
