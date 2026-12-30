# Rule Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.foundation.md)
- Type: [Rule](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.foundation/rule.md)
- Kind: `Methods`
- Members: `35`

The checks of the built-in rules. The generated validators call them; each returns whether the value meets the rule.

<a id="emailaddress"></a>
<a id="emailaddress-string"></a>

## EmailAddress(string?)

- Name: `EmailAddress(string?)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs#L175-L177)

The string has the shape of an email address: one `@`, with something on both sides of it.

```csharp
public static class Rule
{
    public static bool EmailAddress(
        string? value)
    {
        // ...
    }
}
```

## Parameters

- `value` (`string?`)

<a id="empty"></a>
<a id="empty-string"></a>

## Empty(string?)

- Name: `Empty(string?)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

The string is `null`, empty or white space.

```csharp
public static class Rule
{
    public static bool Empty(
        string? value)
    {
        // ...
    }
}
```

## Parameters

- `value` (`string?`)

<a id="empty-t"></a>

## Empty(T)

- Name: `Empty(T)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

The value is `null`, the default of its type, or a collection with no items.

```csharp
public static class Rule
{
    public static bool Empty<T>(
        T value)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)

<a id="equal"></a>
<a id="equal-t-t"></a>

## Equal(T, T)

- Name: `Equal(T, T)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs#L80)

The value equals `other`.

```csharp
public static class Rule
{
    public static bool Equal<T>(
        T value,
        T other)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)
- `other` (`T`)

<a id="exclusivebetween"></a>
<a id="exclusivebetween-t-t-t"></a>
<a id="exclusivebetween-t-t-t-1m27btu"></a>

## ExclusiveBetween(T, T, T)

- Name: `ExclusiveBetween(T, T, T)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

The value is between `min` and `max`, neither of which it may equal.

```csharp
public static class Rule
{
    public static bool ExclusiveBetween<T>(
        T value,
        T min,
        T max)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)
- `min` (`T`)
- `max` (`T`)

<a id="exclusivebetween-t-t-t-12re4i1"></a>

## ExclusiveBetween(T?, T, T)

- Name: `ExclusiveBetween(T?, T, T)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

```csharp
public static class Rule
{
    public static bool ExclusiveBetween<T>(
        T? value,
        T min,
        T max)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T?`)
- `min` (`T`)
- `max` (`T`)

<a id="greaterthan"></a>
<a id="greaterthan-t-t"></a>
<a id="greaterthan-t-t-s0u2df"></a>

## GreaterThan(T, T)

- Name: `GreaterThan(T, T)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

The value is greater than `other`.

```csharp
public static class Rule
{
    public static bool GreaterThan<T>(
        T value,
        T other)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)
- `other` (`T`)

<a id="greaterthan-t-t-1n74y9s"></a>

## GreaterThan(T?, T)

- Name: `GreaterThan(T?, T)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

```csharp
public static class Rule
{
    public static bool GreaterThan<T>(
        T? value,
        T other)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T?`)
- `other` (`T`)

<a id="greaterthanorequalto"></a>
<a id="greaterthanorequalto-t-t"></a>
<a id="greaterthanorequalto-t-t-19ghwnn"></a>

## GreaterThanOrEqualTo(T, T)

- Name: `GreaterThanOrEqualTo(T, T)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

The value is greater than or equal to `other`.

```csharp
public static class Rule
{
    public static bool GreaterThanOrEqualTo<T>(
        T value,
        T other)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)
- `other` (`T`)

<a id="greaterthanorequalto-t-t-1gkwbm8"></a>

## GreaterThanOrEqualTo(T?, T)

- Name: `GreaterThanOrEqualTo(T?, T)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

```csharp
public static class Rule
{
    public static bool GreaterThanOrEqualTo<T>(
        T? value,
        T other)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T?`)
- `other` (`T`)

<a id="inclusivebetween"></a>
<a id="inclusivebetween-t-t-t"></a>
<a id="inclusivebetween-t-t-t-pi8cpo"></a>

## InclusiveBetween(T, T, T)

- Name: `InclusiveBetween(T, T, T)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

The value is between `min` and `max`, either of which it may equal.

```csharp
public static class Rule
{
    public static bool InclusiveBetween<T>(
        T value,
        T min,
        T max)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)
- `min` (`T`)
- `max` (`T`)

<a id="inclusivebetween-t-t-t-1r7j01v"></a>

## InclusiveBetween(T?, T, T)

- Name: `InclusiveBetween(T?, T, T)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

```csharp
public static class Rule
{
    public static bool InclusiveBetween<T>(
        T? value,
        T min,
        T max)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T?`)
- `min` (`T`)
- `max` (`T`)

<a id="isinenum"></a>
<a id="isinenum-t"></a>
<a id="isinenum-t-ohlndy"></a>

## IsInEnum(T)

- Name: `IsInEnum(T)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

The value is one the enumeration names.

```csharp
public static class Rule
{
    public static bool IsInEnum<T>(
        T value)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)

<a id="isinenum-t-18vp85x"></a>

## IsInEnum(T?)

- Name: `IsInEnum(T?)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

```csharp
public static class Rule
{
    public static bool IsInEnum<T>(
        T? value)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T?`)

<a id="length"></a>
<a id="length-string-int-int"></a>

## Length(string?, int, int)

- Name: `Length(string?, int, int)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

The string has between `min` and `max` characters.

```csharp
public static class Rule
{
    public static bool Length(
        string? value,
        int min,
        int max)
    {
        // ...
    }
}
```

## Parameters

- `value` (`string?`)
- `min` (`int`)
- `max` (`int`)

<a id="length-t-int-int"></a>

## Length(T, int, int)

- Name: `Length(T, int, int)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

The collection has between `min` and `max` items.

```csharp
public static class Rule
{
    public static bool Length<T>(
        T value,
        int min,
        int max)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)
- `min` (`int`)
- `max` (`int`)

<a id="lessthan"></a>
<a id="lessthan-t-t"></a>
<a id="lessthan-t-t-4itwz6"></a>

## LessThan(T, T)

- Name: `LessThan(T, T)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

The value is less than `other`.

```csharp
public static class Rule
{
    public static bool LessThan<T>(
        T value,
        T other)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)
- `other` (`T`)

<a id="lessthan-t-t-1uke253"></a>

## LessThan(T?, T)

- Name: `LessThan(T?, T)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

```csharp
public static class Rule
{
    public static bool LessThan<T>(
        T? value,
        T other)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T?`)
- `other` (`T`)

<a id="lessthanorequalto"></a>
<a id="lessthanorequalto-t-t"></a>
<a id="lessthanorequalto-t-t-1jf4yuw"></a>

## LessThanOrEqualTo(T, T)

- Name: `LessThanOrEqualTo(T, T)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

The value is less than or equal to `other`.

```csharp
public static class Rule
{
    public static bool LessThanOrEqualTo<T>(
        T value,
        T other)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)
- `other` (`T`)

<a id="lessthanorequalto-t-t-iau59h"></a>

## LessThanOrEqualTo(T?, T)

- Name: `LessThanOrEqualTo(T?, T)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

```csharp
public static class Rule
{
    public static bool LessThanOrEqualTo<T>(
        T? value,
        T other)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T?`)
- `other` (`T`)

<a id="matches"></a>
<a id="matches-string-regex"></a>

## Matches(string?, Regex)

- Name: `Matches(string?, Regex)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs#L154-L156)

The string matches a regular expression.

```csharp
public static class Rule
{
    public static bool Matches(
        string? value,
        Regex pattern)
    {
        // ...
    }
}
```

## Parameters

- `value` (`string?`)
- `pattern` (`Regex`)

## Exceptions

- `RegexMatchTimeoutException` -- The pattern takes longer than it may ( [ValidationLimits.MaxPatternTime](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.foundation/validationlimits/properties.md#maxpatterntime)), so nothing is known about the string.

<a id="matchesintime"></a>
<a id="matchesintime-string-regex"></a>

## MatchesInTime(string?, Regex)

- Name: `MatchesInTime(string?, Regex)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs#L167-L168)

The check of the `Matches` rule: a pattern that takes longer than it may ( [ValidationLimits.MaxPatternTime](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.foundation/validationlimits/properties.md#maxpatterntime)) has failed. An answer of `false` can so mean that nothing is known. In your own code use [Rule.Matches(string?, Regex)](/LaunchPad/pr-preview/pr-3718/api/rocket.surgery.launchpad.foundation/rule/methods.md#matches-string-regex), which throws then.

```csharp
public static class Rule
{
    public static bool MatchesInTime(
        string? value,
        Regex pattern)
    {
        // ...
    }
}
```

## Parameters

- `value` (`string?`)
- `pattern` (`Regex`)

<a id="maxlength"></a>
<a id="maxlength-string-int"></a>

## MaxLength(string?, int)

- Name: `MaxLength(string?, int)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

The string has at most `max` characters.

```csharp
public static class Rule
{
    public static bool MaxLength(
        string? value,
        int max)
    {
        // ...
    }
}
```

## Parameters

- `value` (`string?`)
- `max` (`int`)

<a id="maxlength-t-int"></a>

## MaxLength(T, int)

- Name: `MaxLength(T, int)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

The collection has at most `max` items.

```csharp
public static class Rule
{
    public static bool MaxLength<T>(
        T value,
        int max)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)
- `max` (`int`)

<a id="minlength"></a>
<a id="minlength-string-int"></a>

## MinLength(string?, int)

- Name: `MinLength(string?, int)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

The string has at least `min` characters.

```csharp
public static class Rule
{
    public static bool MinLength(
        string? value,
        int min)
    {
        // ...
    }
}
```

## Parameters

- `value` (`string?`)
- `min` (`int`)

<a id="minlength-t-int"></a>

## MinLength(T, int)

- Name: `MinLength(T, int)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

The collection has at least `min` items.

```csharp
public static class Rule
{
    public static bool MinLength<T>(
        T value,
        int min)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)
- `min` (`int`)

<a id="notdefault"></a>
<a id="notdefault-t"></a>

## NotDefault(T)

- Name: `NotDefault(T)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs#L49)

The value is not the default of its type: an id that was never assigned, a date that was never set.

```csharp
public static class Rule
{
    public static bool NotDefault<T>(
        T value)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)

<a id="notempty"></a>
<a id="notempty-string"></a>

## NotEmpty(string?)

- Name: `NotEmpty(string?)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

The string is not `null`, empty or white space.

```csharp
public static class Rule
{
    public static bool NotEmpty(
        string? value)
    {
        // ...
    }
}
```

## Parameters

- `value` (`string?`)

<a id="notempty-t"></a>

## NotEmpty(T)

- Name: `NotEmpty(T)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

The value is not `null`, not the default of its type, and not a collection with no items.

```csharp
public static class Rule
{
    public static bool NotEmpty<T>(
        T value)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)

<a id="notequal"></a>
<a id="notequal-t-t"></a>

## NotEqual(T, T)

- Name: `NotEqual(T, T)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs#L84)

The value does not equal `other`.

```csharp
public static class Rule
{
    public static bool NotEqual<T>(
        T value,
        T other)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)
- `other` (`T`)

<a id="notnull"></a>
<a id="notnull-t"></a>

## NotNull(T)

- Name: `NotNull(T)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs#L19)

The value is not `null`.

```csharp
public static class Rule
{
    public static bool NotNull<T>(
        T value)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)

<a id="null"></a>
<a id="null-t"></a>

## Null(T)

- Name: `Null(T)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs#L23)

The value is `null`.

```csharp
public static class Rule
{
    public static bool Null<T>(
        T value)
    {
        // ...
    }
}
```

## Parameters

- `value` (`T`)

<a id="precisionscale"></a>
<a id="precisionscale-decimal-int-int"></a>
<a id="precisionscale-decimal-int-int-slhst"></a>

## PrecisionScale(decimal, int, int)

- Name: `PrecisionScale(decimal, int, int)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

The number has at most `precision` digits, at most `scale` of them after the decimal point. Trailing zeros count as they are written.

```csharp
public static class Rule
{
    public static bool PrecisionScale(
        decimal value,
        int precision,
        int scale)
    {
        // ...
    }
}
```

## Parameters

- `value` (`decimal`)
- `precision` (`int`)
- `scale` (`int`)

<a id="precisionscale-decimal-int-int-j23odg"></a>

## PrecisionScale(decimal?, int, int)

- Name: `PrecisionScale(decimal?, int, int)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs)

The number has at most `precision` digits, at most `scale` of them after the decimal point. Trailing zeros count as they are written.

```csharp
public static class Rule
{
    public static bool PrecisionScale(
        decimal? value,
        int precision,
        int scale)
    {
        // ...
    }
}
```

## Parameters

- `value` (`decimal?`)
- `precision` (`int`)
- `scale` (`int`)

<a id="url"></a>
<a id="url-string"></a>

## Url(string?)

- Name: `Url(string?)`
- Modifiers: `static`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3718-merge.Sha.3851b32ad43f8204c529567189cc2a4792c12314/foundation/src/Foundation/Validation/Rules/Rule.cs#L183)

The string is an absolute `http` or `https` URL.

```csharp
public static class Rule
{
    public static bool Url(
        string? value)
    {
        // ...
    }
}
```

## Parameters

- `value` (`string?`)
