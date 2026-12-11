# IValidationBuilder<T> Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3404/api/rocket.surgery.launchpad.foundation.md)
- Type: [IValidationBuilder<T>](/LaunchPad/pr-preview/pr-3404/api/rocket.surgery.launchpad.foundation/ivalidationbuilder-1.md)
- Kind: `Methods`
- Members: `6`

Declares the rules of `T` in a `Validate` function or an `Validation.IValidatorDefinition`1`. Nothing implements it: the generator reads the calls made on it and writes the checks they describe.

<a id="ensure"></a>
<a id="ensure-func-t-tmember"></a>

## Ensure(Func<T, TMember>)

- Name: `Ensure(Func<T, TMember>)`
- Modifiers: `abstract`
- Returns: [IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3404/api/rocket.surgery.launchpad.foundation/imemberrules-2.md)

Starts the rules of one member, or of the whole value with `x => x`.

```csharp
public interface IValidationBuilder<T>
{
    public abstract IMemberRules<T, TMember> Ensure<TMember>(
        Func<T, TMember> member)
    {
        // ...
    }
}
```

## Parameters

- `member` (`Func<T, TMember>`)
  The member: `x => x.Name`.

## Returns

[IMemberRules<T, TMember>](/LaunchPad/pr-preview/pr-3404/api/rocket.surgery.launchpad.foundation/imemberrules-2.md) -- The rules of the member.

<a id="ensureeach"></a>
<a id="ensureeach-func-t-ienumerable-titem"></a>

## EnsureEach(Func<T, IEnumerable<TItem>>)

- Name: `EnsureEach(Func<T, IEnumerable<TItem>>)`
- Modifiers: `abstract`
- Returns: `IMemberRules<T, TItem>`

Starts the rules of each item of a collection.

```csharp
public interface IValidationBuilder<T>
{
    public abstract IMemberRules<T, TItem> EnsureEach<TItem>(
        Func<T, IEnumerable<TItem>?> items)
    {
        // ...
    }
}
```

## Parameters

- `items` (`Func<T, IEnumerable<TItem>>`)
  The collection: `x => x.Tags`.

## Returns

`IMemberRules<T, TItem>` -- The rules of each item.

<a id="ensureeach-func-t-ienumerable-titem-action-ivalidationbuilder-titem"></a>

## EnsureEach(Func<T, IEnumerable<TItem>>, Action<IValidationBuilder<TItem>>)

- Name: `EnsureEach(Func<T, IEnumerable<TItem>>, Action<IValidationBuilder<TItem>>)`
- Modifiers: `abstract`

Declares the rules of each item of a collection, member by member.

```csharp
public interface IValidationBuilder<T>
{
    public abstract void EnsureEach<TItem>(
        Func<T, IEnumerable<TItem>?> items,
        Action<IValidationBuilder<TItem>> rules)
    {
        // ...
    }
}
```

## Parameters

- `items` (`Func<T, IEnumerable<TItem>>`)
  The collection: `x => x.Stages`.
- `rules` (`Action<IValidationBuilder<TItem>>`)
  The rules of an item.

<a id="include"></a>

## Include

- Name: `Include`
- Modifiers: `abstract`

Applies the rules of another type to the members `T` shares with it by name and type.

```csharp
public interface IValidationBuilder<T>
{
    public abstract void Include<TOther>()
    {
        // ...
    }
}
```

<a id="unless"></a>
<a id="unless-func-t-bool-action-ivalidationbuilder-t"></a>

## Unless(Func<T, bool>, Action<IValidationBuilder<T>>)

- Name: `Unless(Func<T, bool>, Action<IValidationBuilder<T>>)`
- Modifiers: `abstract`

Declares rules that apply only when a condition does not hold.

```csharp
public interface IValidationBuilder<T>
{
    public abstract void Unless(
        Func<T, bool> condition,
        Action<IValidationBuilder<T>> rules)
    {
        // ...
    }
}
```

## Parameters

- `condition` (`Func<T, bool>`)
  The condition.
- `rules` (`Action<IValidationBuilder<T>>`)
  The rules.

<a id="when"></a>
<a id="when-func-t-bool-action-ivalidationbuilder-t"></a>

## When(Func<T, bool>, Action<IValidationBuilder<T>>)

- Name: `When(Func<T, bool>, Action<IValidationBuilder<T>>)`
- Modifiers: `abstract`

Declares rules that apply only when a condition holds.

```csharp
public interface IValidationBuilder<T>
{
    public abstract void When(
        Func<T, bool> condition,
        Action<IValidationBuilder<T>> rules)
    {
        // ...
    }
}
```

## Parameters

- `condition` (`Func<T, bool>`)
  The condition.
- `rules` (`Action<IValidationBuilder<T>>`)
  The rules.
