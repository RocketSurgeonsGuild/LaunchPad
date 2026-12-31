# InheritFromAttribute<T> Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3841/api/rocket.surgery.launchpad.foundation.md)
- Type: [InheritFromAttribute<T>](/LaunchPad/pr-preview/pr-3841/api/rocket.surgery.launchpad.foundation/inheritfromattribute-1.md)
- Kind: `Constructors`
- Members: `1`

Copies the members of another class, record, struct or interface onto this partial class or record, and writes a `With` method that takes their values from one.

<a id="constructor"></a>

## InheritFromAttribute

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3841-merge.Sha.fca232a23d47ae6507d6b9aaa19b5b2d6585ec13/foundation/src/Foundation/InheritFromAttribute.cs#L29-L33)

Copies the members of `T`.

```csharp
public sealed class InheritFromAttribute<T>
{
    public InheritFromAttribute()
    {
        // ...
    }
}
```
