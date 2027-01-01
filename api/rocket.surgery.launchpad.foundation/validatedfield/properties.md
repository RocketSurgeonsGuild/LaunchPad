# ValidatedField Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidatedField](/LaunchPad/api/rocket.surgery.launchpad.foundation/validatedfield.md)
- Kind: `Properties`
- Members: `1`

One field of a value, or of an object in it.

<a id="path"></a>

## Path

- Name: `Path`
- Modifiers: `get`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.10cd3e0e076174cf1247b11c0ac1b1ffbe417653/foundation/src/Foundation/Validation/ValidatedFields.cs#L349)

Where the field is, seen from the whole value: `Stages[0].Thrust`.

```csharp
public string Path { get; }
```
