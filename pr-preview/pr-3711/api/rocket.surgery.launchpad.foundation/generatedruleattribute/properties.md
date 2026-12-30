# GeneratedRuleAttribute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.md)
- Type: [GeneratedRuleAttribute](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/generatedruleattribute.md)
- Kind: `Properties`
- Members: `5`

On a rule method the generator wrote: the member whose rules it checks, and the rules. The method takes the whole value if [GeneratedRuleAttribute.ReadsValue](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/generatedruleattribute/properties.md#readsvalue) says so, then the member's value (unless the rules are about the whole value, and [GeneratedRuleAttribute.Member](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/generatedruleattribute/properties.md#member) is empty), then the values of the members named by [GeneratedRuleAttribute.Reads](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/generatedruleattribute/properties.md#reads), then the [ValidationSink](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/validationsink.md): by reference, or by value with a cancellation token when the method is asynchronous and returns it.

<a id="declaredby"></a>

## DeclaredBy

- Name: `DeclaredBy`
- Modifiers: `nullable` `get; init`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/foundation/src/Foundation/Validation/GeneratedValidatorAttribute.cs)

The name of the function or class validator method the rules were read from. Its value says little; that the generated code names the method is what tells the compiler, and a formatter, that a private `Validate` nobody calls is used.

```csharp
public string? DeclaredBy { get; init; }
```

<a id="member"></a>

## Member

- Name: `Member`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/foundation/src/Foundation/Validation/GeneratedValidatorAttribute.cs#L37)

The member's name.

```csharp
public string Member { get; }
```

<a id="reads"></a>

## Reads

- Name: `Reads`
- Modifiers: `get; init`
- Returns: `string[]`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/foundation/src/Foundation/Validation/GeneratedValidatorAttribute.cs)

The other members of the value the rules read, in the order the method takes them.

```csharp
public string[] Reads { get; init; }
```

<a id="readsvalue"></a>

## ReadsValue

- Name: `ReadsValue`
- Modifiers: `get; init`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/foundation/src/Foundation/Validation/GeneratedValidatorAttribute.cs)

Whether the method takes the whole value first: a rule that calls a method of the value needs it.

```csharp
public bool ReadsValue { get; init; }
```

<a id="rules"></a>

## Rules

- Name: `Rules`
- Modifiers: `get`
- Returns: `IReadOnlyList<string>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/foundation/src/Foundation/Validation/GeneratedValidatorAttribute.cs#L42)

The rules.

```csharp
public IReadOnlyList<string> Rules { get; }
```
