# ValidatedFields Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidatedFields](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/validatedfields.md)
- Kind: `Methods`
- Members: `6`

The fields of a value and of the objects in it that its validator validates, for a form: which object and member a failure's path ( `Stages[0].Thrust`) is about, and the rules of the field an input changed.

<a id="add"></a>
<a id="add-string-object-ivalidator-t"></a>

## Add(string, object?, IValidator<T>)

- Name: `Add(string, object?, IValidator<T>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/foundation/src/Foundation/Validation/ValidatedFields.cs#L113-L136)

Adds what a member holds that has a validator of its own: called by the generated validators.

```csharp
public sealed class ValidatedFields
{
    public void Add<T>(
        string member,
        object? value,
        IValidator<T> validator)
    {
        // ...
    }
}
```

## Parameters

- `member` (`string`)
  The member's name.
- `value` (`object?`)
  The object, or the collection of them.
- `validator` ([IValidator<T>](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/ivalidator-1.md))
  The validator of the object, or of each.

<a id="add-string-object"></a>

## Add(string, object?)

- Name: `Add(string, object?)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/foundation/src/Foundation/Validation/ValidatedFields.cs#L151-L161)

Adds what a member holds whose rules are declared for the member itself: called by the generated validators.

```csharp
public sealed class ValidatedFields
{
    public void Add(
        string member,
        object? value)
    {
        // ...
    }
}
```

## Parameters

- `member` (`string`)
  The member's name.
- `value` (`object?`)
  The object, or the collection of them.

<a id="add-string-ienumerable-titem-action-titem-validatedfields"></a>

## Add(string, IEnumerable<TItem>, Action<TItem, ValidatedFields>)

- Name: `Add(string, IEnumerable<TItem>, Action<TItem, ValidatedFields>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/foundation/src/Foundation/Validation/ValidatedFields.cs#L173-L182)

Adds the items of a member whose rules are declared for the member itself, and the collections in each: called by the generated validators.

```csharp
public sealed class ValidatedFields
{
    public void Add<TItem>(
        string member,
        IEnumerable<TItem>? value,
        Action<TItem, ValidatedFields> nested)
    {
        // ...
    }
}
```

## Parameters

- `member` (`string`)
  The member's name.
- `value` (`IEnumerable<TItem>`)
  The collection.
- `nested` (`Action<TItem, ValidatedFields>`)
  Adds the collections in an item.

<a id="addheld"></a>
<a id="addheld-string-object-bool"></a>

## AddHeld(string, object?, bool)

- Name: `AddHeld(string, object?, bool)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/foundation/src/Foundation/Validation/ValidatedFields.cs#L196-L217)

Adds what a member of a view model holds, which is validated with the type the view model is of: called by the generated validators.

```csharp
public sealed class ValidatedFields
{
    public void AddHeld(
        string member,
        object? value,
        bool hasRules)
    {
        // ...
    }
}
```

## Parameters

- `member` (`string`)
  The member's name.
- `value` (`object?`)
  The object, or the collection of them: view models themselves, or what the type holds.
- `hasRules` (`bool`)
  Whether the validator of the view model can validate the member alone. The rules of one it can't, a view model in the view model, are those registered for the object's type.

<a id="find"></a>
<a id="find-object-string"></a>

## Find(object, string)

- Name: `Find(object, string)`
- Modifiers: `nullable`
- Returns: [ValidatedField?](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/validatedfield.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/foundation/src/Foundation/Validation/ValidatedFields.cs#L73-L101)

A field, to validate it alone.

```csharp
public sealed class ValidatedFields
{
    public ValidatedField? Find(
        object owner,
        string member)
    {
        // ...
    }
}
```

## Parameters

- `owner` (`object`)
  The object that has the member, or the list.
- `member` (`string`)
  The member's name, or the item's index.

## Returns

[ValidatedField?](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.foundation/validatedfield.md) -- The field, or `null` where the validators of the value don't validate the object, or the list has no such item (any more).

<a id="locate"></a>
<a id="locate-string"></a>

## Locate(string)

- Name: `Locate(string)`
- Returns: `(object Owner, string Member)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/foundation/src/Foundation/Validation/ValidatedFields.cs#L49-L60)

The object and member a failure is about.

```csharp
public sealed class ValidatedFields
{
    public (
        object Owner,
        string Member) ValidatedFields.Locate(string path)
    {
        // ...
    }
}
```

## Parameters

- `path` (`string`)
  The failure's path.

## Returns

`(object Owner, string Member)` -- The object that has the member, and the member's name. For an item of a list it is the list and the item's index, as in a form's `For="() => Model.Names[0]"`. A path that leads to no object the validators validate is the whole value's.
