# ValidatedField Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3735/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidatedField](/LaunchPad/pr-preview/pr-3735/api/rocket.surgery.launchpad.foundation/validatedfield.md)
- Kind: `Properties`
- Members: `1`

One field of a value, or of an object in it.

<a id="path"></a>

## Path

- Name: `Path`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3735-merge.Sha.131c889344004a785d186f1a0cb64c8e7f0b2535/foundation/src/Foundation/Validation/ValidatedFields.cs#L349)

Where the field is, seen from the whole value: `Stages[0].Thrust`.

```csharp
public string Path { get; }
```
